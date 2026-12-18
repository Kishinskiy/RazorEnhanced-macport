using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace System.Windows.Forms
{
    /// <summary>
    /// Base class for Razor Enhanced forms in native macOS mode.
    /// WinForms is used only as a headless control model; every actual window
    /// is rendered by the native SwiftUI host and synchronized via NativeUI.
    /// </summary>
    public class NativeForm : Form
    {
        internal bool NativeShown;
        internal bool NativeHidden;
        internal bool NativeClosed;
        internal bool NativeClosing;
        internal DateTime NativeOpenedAt;

        public new void Show()
        {
            if (!Assistant.NativeUI.Enabled)
            {
                base.Show();
                return;
            }
            Assistant.NativeUI.ShowForm(this, false);
        }

        public new void Show(IWin32Window owner)
        {
            Show();
        }

        public new DialogResult ShowDialog()
        {
            if (!Assistant.NativeUI.Enabled)
                return base.ShowDialog();
            return Assistant.NativeUI.ShowForm(this, true);
        }

        public new DialogResult ShowDialog(IWin32Window owner)
        {
            if (!Assistant.NativeUI.Enabled)
                return base.ShowDialog(owner);
            return Assistant.NativeUI.ShowForm(this, true);
        }

        public new void Hide()
        {
            if (!Assistant.NativeUI.Enabled)
            {
                base.Hide();
                return;
            }
            Assistant.NativeUI.HideForm(this);
        }

        public new void Close()
        {
            if (!Assistant.NativeUI.Enabled)
            {
                base.Close();
                return;
            }
            Assistant.NativeUI.CloseForm(this, CloseReason.UserClosing);
        }

        public new void BringToFront()
        {
            if (!Assistant.NativeUI.Enabled)
                base.BringToFront();
        }

        public new void Activate()
        {
            if (!Assistant.NativeUI.Enabled)
                base.Activate();
        }
    }
}

namespace Assistant
{
    /// <summary>
    /// Headless WinForms <-> native macOS UI bridge.
    ///
    /// The plugin keeps running the existing Razor WinForms UI code, but never
    /// creates an OS window / X11 connection. All forms and controls stay as
    /// plain managed objects on a dedicated UI thread. The native SwiftUI app
    /// receives control-tree snapshots over a loopback TCP socket and sends
    /// user actions back.
    /// </summary>
    internal static class NativeUI
    {
        internal static readonly bool Enabled = true;

        private static int s_UiThreadId;
        private static readonly ConcurrentQueue<Action> s_Queue = new();
        private static readonly AutoResetEvent s_Wake = new(false);
        private static readonly List<NativeForm> s_Forms = new();
        private static readonly Dictionary<NativeForm, int> s_FormIds = new(ReferenceEqualityComparer<NativeForm>.Instance);
        private static readonly Dictionary<NativeForm, string> s_LastSnapshots = new(ReferenceEqualityComparer<NativeForm>.Instance);
        private static readonly Dictionary<NativeForm, bool> s_Visible = new(ReferenceEqualityComparer<NativeForm>.Instance);
        private static readonly Dictionary<Control, int> s_ControlIds = new();
        private static int s_NextFormId = 1;
        private static int s_NextControlId = 1000000;
        private static volatile bool s_Dirty = true;
        private static DateTime s_LastPeriodic = DateTime.MinValue;
        private static bool s_Running;
        private static TcpClient s_Client;
        private static StreamWriter s_Writer;
        private static readonly object s_WriteLock = new();
        private static Thread s_ReaderThread;
        private static NativeForm s_ModalForm;

        private static readonly MethodInfo s_OnLoad = typeof(Form).GetMethod("OnLoad", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnShown = typeof(Form).GetMethod("OnShown", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnFormClosing = typeof(Form).GetMethod("OnFormClosing", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnFormClosed = typeof(Form).GetMethod("OnFormClosed", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnClick = typeof(Control).GetMethod("OnClick", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnDoubleClick = typeof(Control).GetMethod("OnDoubleClick", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnLeave = typeof(Control).GetMethod("OnLeave", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnValidated = typeof(Control).GetMethod("OnValidated", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnCellValueChanged = typeof(DataGridView).GetMethod("OnCellValueChanged", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnCellEndEdit = typeof(DataGridView).GetMethod("OnCellEndEdit", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo s_OnItemCheck = typeof(CheckedListBox).GetMethod("OnItemCheck", BindingFlags.Instance | BindingFlags.NonPublic);

        internal class ReferenceEqualityComparer<T> : IEqualityComparer<T> where T : class
        {
            internal static readonly ReferenceEqualityComparer<T> Instance = new();
            public bool Equals(T x, T y) => ReferenceEquals(x, y);
            public int GetHashCode(T obj) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(obj);
        }

        internal static bool IsUiThread => Thread.CurrentThread.ManagedThreadId == s_UiThreadId;

        internal static void Invoke(Action action)
        {
            if (action == null)
                return;
            if (s_UiThreadId == 0 || IsUiThread)
            {
                action();
                MarkDirty();
                return;
            }
            using ManualResetEventSlim done = new(false);
            Exception error = null;
            s_Queue.Enqueue(() =>
            {
                try { action(); }
                catch (Exception e) { error = e; }
                finally { done.Set(); }
            });
            s_Wake.Set();
            done.Wait();
            if (error != null)
                Utility.Logger.Debug("NativeUI.Invoke error: " + error);
        }

        internal static void Invoke(Delegate action)
        {
            if (action == null)
                return;
            Invoke(() => action.DynamicInvoke());
        }

        internal static object Invoke(Delegate action, params object[] args)
        {
            if (action == null)
                return null;
            if (s_UiThreadId == 0 || IsUiThread)
            {
                object result = action.DynamicInvoke(args);
                MarkDirty();
                return result;
            }
            object returnValue = null;
            Exception error = null;
            using ManualResetEventSlim done = new(false);
            s_Queue.Enqueue(() =>
            {
                try { returnValue = action.DynamicInvoke(args); }
                catch (Exception e) { error = e; }
                finally { done.Set(); }
            });
            s_Wake.Set();
            done.Wait();
            if (error != null)
                throw error;
            return returnValue;
        }

        internal static T Invoke<T>(Func<T> func)
        {
            if (func == null)
                return default;
            if (s_UiThreadId == 0 || IsUiThread)
            {
                T result = func();
                MarkDirty();
                return result;
            }
            T returnValue = default;
            Exception error = null;
            using ManualResetEventSlim done = new(false);
            s_Queue.Enqueue(() =>
            {
                try { returnValue = func(); }
                catch (Exception e) { error = e; }
                finally { done.Set(); }
            });
            s_Wake.Set();
            done.Wait();
            if (error != null)
                throw error;
            return returnValue;
        }

        internal static void Post(Action action)
        {
            if (action == null)
                return;
            if (s_UiThreadId != 0 && IsUiThread)
            {
                action();
                MarkDirty();
                return;
            }
            s_Queue.Enqueue(action);
            s_Wake.Set();
        }

        internal static void Post(Delegate action)
        {
            if (action == null)
                return;
            Post(() => action.DynamicInvoke());
        }

        internal static void Post(Delegate action, params object[] args)
        {
            if (action == null)
                return;
            Post(() => action.DynamicInvoke(args));
        }

        internal static void MarkDirty()
        {
            s_Dirty = true;
            s_Wake.Set();
        }

        internal static void Start()
        {
            if (!Enabled)
                return;
            if (s_Running)
                return;

            s_UiThreadId = Thread.CurrentThread.ManagedThreadId;
            s_Running = true;
            ConnectToHost();
            if (s_Client == null)
            {
                Utility.Logger.Debug("NativeUI: could not connect to native UI host");
                // Continue anyway: the game/Razor logic should not crash just
                // because the native UI isn't running.
            }
        }

        internal static void RunMainLoop(NativeForm mainForm)
        {
            s_UiThreadId = Thread.CurrentThread.ManagedThreadId;
            ShowForm(mainForm, false);
            UiLoop();
        }

        internal static void RunLoop()
        {
            UiLoop();
        }

        private static void ConnectToHost()
        {
            string portText = Environment.GetEnvironmentVariable("RAZOR_UI_PORT");
            if (!int.TryParse(portText, out int port) || port <= 0)
                return;

            for (int attempt = 0; attempt < 100; attempt++)
            {
                try
                {
                    TcpClient client = new();
                    client.NoDelay = true;
                    client.Connect("127.0.0.1", port);
                    s_Client = client;
                    NetworkStream stream = client.GetStream();
                    s_Writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
                    SendPacket(new JObject { ["type"] = "hello", ["pid"] = System.Diagnostics.Process.GetCurrentProcess().Id });

                    s_ReaderThread = new Thread(ReadLoop) { IsBackground = true, Name = "Razor Native UI Reader" };
                    s_ReaderThread.Start();
                    return;
                }
                catch
                {
                    Thread.Sleep(100);
                }
            }
        }

        private static void ReadLoop()
        {
            try
            {
                StreamReader reader = new(s_Client.GetStream(), Encoding.UTF8);
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    if (string.IsNullOrWhiteSpace(line))
                        continue;
                    string message = line;
                    s_Queue.Enqueue(() =>
                    {
                        try { HandleIncoming(message); }
                        catch (Exception e) { Utility.Logger.Debug("NativeUI action error: " + e); }
                        MarkDirty();
                    });
                    s_Wake.Set();
                }
            }
            catch (Exception e)
            {
                Utility.Logger.Debug("NativeUI reader stopped: " + e.Message);
            }
        }

        private static void SendPacket(JObject packet)
        {
            lock (s_WriteLock)
            {
                if (s_Writer == null)
                    return;
                try
                {
                    s_Writer.WriteLine(packet.ToString(Formatting.None));
                }
                catch (Exception e)
                {
                    Utility.Logger.Debug("NativeUI write error: " + e.Message);
                    s_Writer = null;
                }
            }
        }

        private static void UiLoop()
        {
            if (s_UiThreadId == 0)
                s_UiThreadId = Thread.CurrentThread.ManagedThreadId;
            while (s_Running)
            {
                bool didWork = false;
                while (s_Queue.TryDequeue(out Action action))
                {
                    didWork = true;
                    try { action(); }
                    catch (Exception e) { Utility.Logger.Debug("NativeUI UI action error: " + e); }
                }

                DateTime now = DateTime.UtcNow;
                if (s_Dirty || (now - s_LastPeriodic).TotalMilliseconds >= 250)
                {
                    s_Dirty = false;
                    s_LastPeriodic = now;
                    FlushSnapshots();
                }

                if (!didWork)
                    s_Wake.WaitOne(25);
            }
        }

        private static int GetFormId(NativeForm form)
        {
            if (!s_FormIds.TryGetValue(form, out int id))
            {
                id = s_NextFormId++;
                s_FormIds[form] = id;
            }
            return id;
        }

        private static int GetControlId(Control control)
        {
            if (!s_ControlIds.TryGetValue(control, out int id))
            {
                id = s_NextControlId++;
                s_ControlIds[control] = id;
            }
            return id;
        }

        internal static DialogResult ShowForm(NativeForm form, bool modal)
        {
            if (!Enabled)
                return DialogResult.None;

            if (form.NativeClosed)
            {
                form.NativeClosed = false;
                form.NativeShown = false;
            }

            bool firstShow = !s_Forms.Contains(form);
            if (firstShow)
            {
                s_Forms.Add(form);
                s_Visible[form] = true;
                NativeForm nf = form as NativeForm;
                if (nf != null)
                {
                    nf.NativeHidden = false;
                    nf.NativeOpenedAt = DateTime.UtcNow;
                }
                try
                {
                    s_OnLoad?.Invoke(form, new object[] { EventArgs.Empty });
                }
                catch (Exception e)
                {
                    Utility.Logger.Debug("NativeUI OnLoad error: " + e);
                }
                if (!form.NativeClosed)
                {
                    try { s_OnShown?.Invoke(form, new object[] { EventArgs.Empty }); }
                    catch (Exception e) { Utility.Logger.Debug("NativeUI OnShown error: " + e); }
                }
            }
            else
            {
                s_Visible[form] = true;
                NativeForm nf = form as NativeForm;
                if (nf != null)
                    nf.NativeHidden = false;
            }

            MarkDirty();
            FlushSnapshots();

            if (!modal)
                return DialogResult.None;

            NativeForm previousModal = s_ModalForm;
            s_ModalForm = form;
            try
            {
                while (!form.NativeClosed && !form.IsDisposed && s_Forms.Contains(form))
                {
                    while (s_Queue.TryDequeue(out Action action))
                    {
                        try { action(); }
                        catch (Exception e) { Utility.Logger.Debug("NativeUI modal action error: " + e); }
                    }
                    FlushSnapshots();
                    s_Wake.WaitOne(15);
                }
            }
            finally
            {
                s_ModalForm = previousModal;
            }

            NativeForm nf2 = form as NativeForm;
            if (nf2 != null)
                nf2.NativeShown = false;
            DialogResult result = form.DialogResult;
            if (result == DialogResult.None)
                result = DialogResult.Cancel;
            return result;
        }

        internal static void HideForm(NativeForm form)
        {
            if (!Enabled || form == null)
                return;
            if (!s_Forms.Contains(form))
                return;
            s_Visible[form] = false;
            NativeForm nf = form as NativeForm;
            if (nf != null)
                nf.NativeHidden = true;
            MarkDirty();
        }

        internal static void CloseForm(NativeForm form, CloseReason reason)
        {
            if (!Enabled || form == null)
                return;
            if (form.NativeClosing || form.NativeClosed)
                return;
            form.NativeClosing = true;
            try
            {
                FormClosingEventArgs args = new(reason, false);
                try { s_OnFormClosing?.Invoke(form, new object[] { args }); }
                catch (Exception e) { Utility.Logger.Debug("NativeUI OnFormClosing error: " + e); }
                if (args.Cancel)
                    return;

                form.NativeClosed = true;
                s_Visible[form] = false;
                s_Forms.Remove(form);
                s_LastSnapshots.Remove(form);
                s_Visible.Remove(form);
                NativeForm nf = form as NativeForm;
                if (nf != null)
                    nf.NativeShown = false;

                try { s_OnFormClosed?.Invoke(form, new object[] { new FormClosedEventArgs(reason) }); }
                catch (Exception e) { Utility.Logger.Debug("NativeUI OnFormClosed error: " + e); }

                int formId = GetFormId(form);
                NativeForm closingForm = form;
                SendPacket(new JObject { ["type"] = "closeForm", ["form"] = formId });
                // No further controls need to be sent for this form.
                s_LastSnapshots.Remove(closingForm);
                MarkDirty();
            }
            finally
            {
                form.NativeClosing = false;
            }
        }

        internal static void HandleIncoming(string json)
        {
            JObject msg;
            try { msg = JObject.Parse(json); }
            catch { return; }

            string type = (string)msg["type"];
            if (type == "action")
                HandleAction(msg);
            else if (type == "resizeForm")
            {
                int formId = msg["form"]?.Value<int>() ?? 0;
                NativeForm form = s_Forms.FirstOrDefault(f => GetFormId(f) == formId);
                if (form != null)
                {
                    int w = msg["width"]?.Value<int>() ?? form.Width;
                    int h = msg["height"]?.Value<int>() ?? form.Height;
                    int x = msg["x"]?.Value<int>() ?? form.Left;
                    int y = msg["y"]?.Value<int>() ?? form.Top;
                    try
                    {
                        form.SetBounds(x, y, Math.Max(100, w), Math.Max(60, h));
                        Utility.Logger.Debug($"NativeUI resize form {formId}: {x},{y} {w}x{h}");
                    }
                    catch (Exception e) { Utility.Logger.Debug("NativeUI resize error: " + e); }
                    MarkDirty();
                }
            }
        }

        private static Control FindControl(NativeForm form, int controlId)
        {
            int formId = GetFormId(form);
            if (controlId == formId)
                return form;
            return FindControlRecursive(form, controlId);
        }

        private static Control FindControlRecursive(Control parent, int controlId)
        {
            foreach (Control c in parent.Controls)
            {
                if (GetControlId(c) == controlId)
                    return c;
                Control found = FindControlRecursive(c, controlId);
                if (found != null)
                    return found;
            }
            return null;
        }

        private static void HandleAction(JObject msg)
        {
            int formId = msg["form"]?.Value<int>() ?? 0;
            int controlId = msg["control"]?.Value<int>() ?? 0;
            string action = (string)msg["action"] ?? "";
            NativeForm form = s_Forms.FirstOrDefault(f => GetFormId(f) == formId);
            if (form == null)
                return;

            Control control = FindControl(form, controlId) ?? form;

            Control previousFocus = s_FocusedControl;
            if (action != "leave" && action != "close" && action != "dialogResult")
                SetNativeFocus(control);
            else if (action == "leave")
                SetNativeFocus(null);

            try
            {
                switch (action)
                {
                    case "click":
                    case "activate":
                        HandleClick(form, control, action == "activate");
                        break;
                    case "setText":
                        HandleSetText(form, control, msg["value"]?.ToString() ?? "");
                        break;
                    case "setChecked":
                        HandleSetChecked(form, control, msg["value"]?.Value<bool>() ?? false);
                        break;
                    case "setSelectedIndex":
                        HandleSetSelectedIndex(form, control, msg["value"]?.Value<int>() ?? -1);
                        break;
                    case "setItemChecked":
                        HandleSetItemChecked(form, control, msg["index"]?.Value<int>() ?? -1, msg["value"]?.Value<bool>() ?? false);
                        break;
                    case "setValue":
                        HandleSetValue(form, control, msg["value"]);
                        break;
                    case "setCell":
                        HandleSetCell(form, control, msg["row"]?.Value<int>() ?? -1, msg["col"]?.Value<int>() ?? -1, msg["value"]?.ToString() ?? "");
                        break;
                    case "setCellChecked":
                        HandleSetCellChecked(form, control, msg["row"]?.Value<int>() ?? -1, msg["col"]?.Value<int>() ?? -1, msg["value"]?.Value<bool>() ?? false);
                        break;
                    case "selectListView":
                        if (control is ListView lv)
                        {
                            lv.SelectedIndices.Clear();
                            int idx = msg["value"]?.Value<int>() ?? -1;
                            if (idx >= 0 && idx < lv.Items.Count)
                                lv.Items[idx].Selected = true;
                        }
                        break;
                    case "leave":
                        InvokeProtected(s_OnLeave, control, EventArgs.Empty);
                        InvokeProtected(s_OnValidated, control, EventArgs.Empty);
                        break;
                    case "close":
                        CloseForm(form, CloseReason.UserClosing);
                        break;
                    case "dialogResult":
                        string dr = (string)msg["value"] ?? "Cancel";
                        if (Enum.TryParse(dr, out DialogResult parsed))
                            form.DialogResult = parsed;
                        CloseForm(form, CloseReason.UserClosing);
                        break;
                }
            }
            catch (Exception e)
            {
                Utility.Logger.Debug($"NativeUI action {action} on {control.GetType().Name} failed: {e}");
            }
            if (action != "leave" && action != "close" && action != "dialogResult")
                SetNativeFocus(null);
            MarkDirty();
        }

        private static void HandleClick(NativeForm form, Control control, bool doubleClick)
        {
            if (control is IButtonControl button && button.DialogResult != DialogResult.None)
            {
                DialogResult buttonResult = button.DialogResult;
                InvokeProtected(s_OnClick, control, EventArgs.Empty);
                if (!form.NativeClosed && s_Forms.Contains(form))
                {
                    form.DialogResult = buttonResult;
                    CloseForm(form, CloseReason.UserClosing);
                }
                return;
            }

            if (control is CheckBox || control is RadioButton)
            {
                // Native side sends setChecked for toggles; clicking label merely invokes Click.
            }

            InvokeProtected(doubleClick ? s_OnDoubleClick : s_OnClick, control, EventArgs.Empty);

            if (control is Button clickedButton && clickedButton.DialogResult != DialogResult.None && !form.NativeClosed)
            {
                form.DialogResult = clickedButton.DialogResult;
                CloseForm(form, CloseReason.UserClosing);
            }
        }

        private static void HandleSetText(NativeForm form, Control control, string value)
        {
            if (control is TextBoxBase tb)
            {
                if (tb.Text != value)
                    tb.Text = value;
            }
            else if (control is FastColoredTextBoxNS.FastColoredTextBox fctb)
            {
                if (fctb.Text != value)
                    fctb.Text = value;
            }
        }

        private static void HandleSetChecked(NativeForm form, Control control, bool value)
        {
            if (control is CheckBox cb)
            {
                if (cb.Checked != value)
                    cb.Checked = value;
            }
            else if (control is RadioButton rb)
            {
                if (rb.Checked != value && value)
                    rb.Checked = true;
            }
        }

        private static void HandleSetSelectedIndex(NativeForm form, Control control, int index)
        {
            if (control is ComboBox combo)
            {
                if (index >= 0 && index < combo.Items.Count && combo.SelectedIndex != index)
                    combo.SelectedIndex = index;
            }
            else if (control is ListBox listBox)
            {
                if (index >= -1 && index < listBox.Items.Count && listBox.SelectedIndex != index)
                    listBox.SelectedIndex = index;
            }
            else if (control is TabControl tab)
            {
                if (index >= 0 && index < tab.TabPages.Count && tab.SelectedIndex != index)
                    tab.SelectedIndex = index;
            }
        }

        private static void HandleSetItemChecked(NativeForm form, Control control, int index, bool value)
        {
            if (control is CheckedListBox clb && index >= 0 && index < clb.Items.Count)
            {
                bool old = clb.GetItemChecked(index);
                if (old != value)
                {
                    ItemCheckEventArgs args = new(index, value ? CheckState.Checked : CheckState.Unchecked, old ? CheckState.Checked : CheckState.Unchecked);
                    s_OnItemCheck?.Invoke(clb, new object[] { args });
                    clb.SetItemChecked(index, args.NewValue == CheckState.Checked);
                }
            }
        }

        private static void HandleSetValue(NativeForm form, Control control, JToken value)
        {
            if (control is TrackBar bar)
            {
                int v = value?.Value<int>() ?? bar.Value;
                if (bar.Value != v)
                    bar.Value = v;
            }
            else if (control is NumericUpDown num)
            {
                decimal v = value?.Value<decimal>() ?? num.Value;
                if (num.Value != v)
                    num.Value = v;
            }
            else if (control is ProgressBar pb)
            {
                int v = value?.Value<int>() ?? pb.Value;
                if (pb.Value != v)
                    pb.Value = v;
            }
        }

        private static void HandleSetCell(NativeForm form, Control control, int row, int col, string value)
        {
            if (control is DataGridView grid && row >= 0 && row < grid.Rows.Count && col >= 0 && col < grid.Columns.Count)
            {
                DataGridViewCell cell = grid.Rows[row].Cells[col];
                object newValue = value;
                Type valueType = cell.ValueType ?? typeof(string);
                try
                {
                    if (valueType == typeof(string))
                        newValue = value;
                    else if (valueType == typeof(int))
                        newValue = Convert.ToInt32(value, 16);
                    else if (valueType == typeof(uint))
                        newValue = Convert.ToUInt32(value, 16);
                    else if (valueType == typeof(ushort))
                        newValue = Convert.ToUInt16(value, 16);
                    else
                        newValue = Convert.ChangeType(value, valueType);
                }
                catch
                {
                    newValue = value;
                }

                if (!Equals(cell.Value?.ToString(), newValue?.ToString()) || !Equals(cell.Value, newValue))
                {
                    cell.Value = newValue;
                    s_OnCellValueChanged?.Invoke(grid, new object[] { new DataGridViewCellEventArgs(col, row) });
                    s_OnCellEndEdit?.Invoke(grid, new object[] { new DataGridViewCellEventArgs(col, row) });
                }
            }
        }

        private static void HandleSetCellChecked(NativeForm form, Control control, int row, int col, bool value)
        {
            if (control is DataGridView grid && row >= 0 && row < grid.Rows.Count && col >= 0 && col < grid.Columns.Count)
            {
                DataGridViewCell cell = grid.Rows[row].Cells[col];
                object newValue = value;
                if (cell.ValueType != null && cell.ValueType != typeof(bool))
                    newValue = value.ToString();
                if (!Equals(cell.Value, newValue))
                {
                    cell.Value = newValue;
                    s_OnCellValueChanged?.Invoke(grid, new object[] { new DataGridViewCellEventArgs(col, row) });
                    s_OnCellEndEdit?.Invoke(grid, new object[] { new DataGridViewCellEventArgs(col, row) });
                }
            }
        }

        private static void InvokeProtected(MethodInfo method, Control control, EventArgs args)
        {
            try
            {
                method?.Invoke(control, new object[] { args });
            }
            catch (TargetInvocationException tie)
            {
                if (tie.InnerException != null)
                    throw tie.InnerException;
                throw;
            }
        }

        private static void FlushSnapshots()
        {
            if (s_Writer == null)
                return;

            foreach (NativeForm form in s_Forms.ToArray())
            {
                try
                {
                    string json = BuildFormSnapshot(form);
                    if (json == null)
                        continue;
                    if (s_LastSnapshots.TryGetValue(form, out string last) && last == json)
                        continue;
                    s_LastSnapshots[form] = json;
                    lock (s_WriteLock)
                    {
                        if (s_Writer != null)
                            s_Writer.WriteLine(json);
                    }
                }
                catch (Exception e)
                {
                    Utility.Logger.Debug("NativeUI snapshot error: " + e);
                }
            }
        }

        private static string BuildFormSnapshot(NativeForm form)
        {
            int formId = GetFormId(form);
            int width = Math.Max(100, form.Width);
            int height = Math.Max(60, form.Height);
            JObject root = new()
            {
                ["type"] = "form",
                ["id"] = formId,
                ["title"] = form.Text ?? "",
                ["x"] = form.Left,
                ["y"] = form.Top,
                ["width"] = width,
                ["height"] = height,
                ["visible"] = s_Visible.TryGetValue(form, out bool vis) ? vis : true,
                ["resizable"] = form.FormBorderStyle == FormBorderStyle.Sizable || form.FormBorderStyle == FormBorderStyle.SizableToolWindow,
                ["controlBox"] = form.ControlBox,
                ["topMost"] = form.TopMost,
                ["opacity"] = form.Opacity,
                ["modal"] = s_ModalForm == form,
                ["nodes"] = new JArray()
            };

            JArray nodes = (JArray)root["nodes"];
            foreach (Control child in form.Controls)
                CollectNode(child, 0, 0, nodes, null, 0);

            return root.ToString(Formatting.None);
        }

        private static void CollectNode(Control control, int parentX, int parentY, JArray nodes, TabPage tabFilter, int depth)
        {
            if (control == null || depth > 40)
                return;

            if (control is TabPage tabPage)
            {
                return;
            }

            if (control is TabControl tabControl)
            {
                int tx = parentX + control.Left;
                int ty = parentY + control.Top;
                JObject tabNode = BuildBaseNode(control, tx, ty);
                tabNode["type"] = "TabControl";

                JArray tabs = new();
                foreach (TabPage page in tabControl.TabPages)
                    tabs.Add(page.Text ?? "");
                tabNode["tabs"] = tabs;
                tabNode["selectedIndex"] = tabControl.SelectedIndex;
                tabNode["text"] = "";
                nodes.Add(tabNode);

                if (tabControl.SelectedIndex >= 0 && tabControl.SelectedIndex < tabControl.TabPages.Count)
                {
                    TabPage selectedPage = tabControl.TabPages[tabControl.SelectedIndex];
                    // TabPage.Location is unreliable in headless WinForms; the
                    // tab strip is rendered natively with a fixed 24px header.
                    int pageOffsetX = tx + 4;
                    int pageOffsetY = ty + 24;
                    foreach (Control c in selectedPage.Controls)
                        CollectNode(c, pageOffsetX, pageOffsetY, nodes, selectedPage, depth + 1);
                }
                return;
            }

            int ax = parentX + control.Left;
            int ay = parentY + control.Top;

            // Controls inside containers are positioned relative to the container's client area.
            if (control is GroupBox || control is Panel || control is SplitContainer || control is TabPage)
            {
                ax = parentX + control.Left;
                ay = parentY + control.Top;
            }

            JObject node = BuildBaseNode(control, ax, ay);
            string kind = ClassifyControl(control);
            node["type"] = kind;

            if (control is TextBoxBase tbb && !(control is FastColoredTextBoxNS.FastColoredTextBox))
            {
                node["multiline"] = tbb.Multiline;
                node["readOnly"] = tbb.ReadOnly;
                if (control is TextBox tb && tb.PasswordChar != '\0')
                    node["password"] = true;
            }

            if (control is ComboBox combo)
                node["items"] = new JArray(combo.Items.Cast<object>().Select(i => i?.ToString() ?? "").ToArray());
            else if (control is CheckedListBox clb)
            {
                JArray items = new(), checks = new();
                int count = Math.Min(clb.Items.Count, 2000);
                for (int i = 0; i < count; i++)
                {
                    items.Add(clb.Items[i]?.ToString() ?? "");
                    checks.Add(clb.GetItemChecked(i));
                }
                node["items"] = items;
                node["checkedItems"] = checks;
            }
            else if (control is ListBox lb)
                node["items"] = new JArray(lb.Items.Cast<object>().Take(2000).Select(i => i?.ToString() ?? "").ToArray());
            else if (control is TrackBar bar)
            {
                node["min"] = bar.Minimum;
                node["max"] = bar.Maximum;
                node["value"] = bar.Value;
            }
            else if (control is ProgressBar pb)
            {
                node["min"] = pb.Minimum;
                node["max"] = pb.Maximum;
                node["value"] = pb.Value;
            }
            else if (control is DataGridView grid)
                FillDataGridView(grid, node);
            else if (control is ListView listView)
                FillListView(listView, node);
            else if (control is TreeView treeView)
                node["tree"] = SerializeTreeNodes(treeView.Nodes, 0);
            else if (control is LinkLabel link)
            {
                node["text"] = link.Text ?? "";
                node["link"] = true;
            }

            nodes.Add(node);

            if (control is TabControl || control is TabPage)
                return;

            // ToolStrip/DropDown menus are not part of the visual hierarchy.
            if (control is ToolStrip || control is ContextMenuStrip)
                return;

            foreach (Control child in control.Controls)
                CollectNode(child, ax, ay, nodes, tabFilter, depth + 1);
        }

        private static JObject BuildBaseNode(Control control, int x, int y)
        {
            JObject node = new()
            {
                ["id"] = GetControlId(control),
                ["name"] = control.Name ?? "",
                ["x"] = x,
                ["y"] = y,
                ["w"] = control.Width,
                ["h"] = control.Height,
                ["visible"] = IsEffectivelyVisible(control),
                ["enabled"] = control.Enabled,
                ["text"] = control.Text ?? "",
                ["back"] = control.BackColor.ToArgb(),
                ["fore"] = control.ForeColor.ToArgb(),
                ["fontSize"] = control.Font?.SizeInPoints ?? 8,
                ["bold"] = control.Font != null && control.Font.Bold
            };
            if (control is CheckBox cb)
            {
                node["checked"] = cb.Checked;
                node["threeState"] = cb.ThreeState;
            }
            else if (control is RadioButton rb)
                node["checked"] = rb.Checked;
            else if (control is ComboBox combo)
                node["selectedIndex"] = combo.SelectedIndex;
            else if (control is ListBox lb)
                node["selectedIndex"] = lb.SelectedIndex;
            else if (control is TabControl tc)
                node["selectedIndex"] = tc.SelectedIndex;
            else if (control is PictureBox)
                node["type"] = "PictureBox";
            return node;
        }

        private static readonly MethodInfo s_GetVisibleInternal =
            typeof(Control).GetMethod("get_VisibleInternal", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo s_HasFocusField =
            typeof(Control).GetField("has_focus", BindingFlags.Instance | BindingFlags.NonPublic);
        private static Control s_FocusedControl;

        private static void SetNativeFocus(Control control)
        {
            try
            {
                if (s_FocusedControl != null && s_HasFocusField != null)
                    s_HasFocusField.SetValue(s_FocusedControl, false);
                s_FocusedControl = control;
                if (s_FocusedControl != null && s_HasFocusField != null)
                    s_HasFocusField.SetValue(s_FocusedControl, true);
            }
            catch
            {
            }
        }

        private static bool IsSelfVisible(Control control)
        {
            try
            {
                if (s_GetVisibleInternal != null)
                    return (bool)s_GetVisibleInternal.Invoke(control, null);
            }
            catch
            {
            }
            return control.Visible;
        }

        private static bool IsEffectivelyVisible(Control control)
        {
            Control c = control;
            int guard = 0;
            while (c != null && guard++ < 50)
            {
                if (c is Form)
                    return true; // form-level visibility is tracked separately in s_Visible
                if (c is TabPage tabPage)
                {
                    if (c.Parent is TabControl ownerTabs && ownerTabs.SelectedTab != tabPage)
                        return false;
                    c = c.Parent;
                    continue;
                }
                if (!IsSelfVisible(c))
                    return false;
                c = c.Parent;
            }
            return true;
        }

        private static string ClassifyControl(Control control)
        {
            if (control is FastColoredTextBoxNS.FastColoredTextBox)
                return "TextArea";
            if (control is RichTextBox)
                return "RichText";
            if (control is TextBox || control is MaskedTextBox)
                return "TextBox";
            if (control is Label && control is LinkLabel)
                return "LinkLabel";
            if (control is Label)
                return "Label";
            if (control is Button)
                return "Button";
            if (control is CheckBox)
                return "CheckBox";
            if (control is RadioButton)
                return "RadioButton";
            if (control is ComboBox)
                return "ComboBox";
            if (control is CheckedListBox)
                return "CheckedListBox";
            if (control is ListBox)
                return "ListBox";
            if (control is DataGridView)
                return "DataGridView";
            if (control is ListView)
                return "ListView";
            if (control is TreeView)
                return "TreeView";
            if (control is TrackBar)
                return "TrackBar";
            if (control is ProgressBar)
                return "ProgressBar";
            if (control is PictureBox)
                return "PictureBox";
            if (control is GroupBox)
                return "GroupBox";
            if (control is TabControl)
                return "TabControl";
            if (control is Panel || control is SplitContainer || control is TableLayoutPanel || control is FlowLayoutPanel)
                return "Container";
            if (control is PropertyGrid)
                return "PropertyGrid";
            if (control is Splitter)
                return "Splitter";
            if (control is ToolTip)
                return "Hidden";
            return "Container";
        }

        private static void FillDataGridView(DataGridView grid, JObject node)
        {
            JArray columns = new();
            JArray colWidths = new();
            foreach (DataGridViewColumn column in grid.Columns)
            {
                if (!column.Visible)
                    continue;
                columns.Add(column.HeaderText ?? "");
                colWidths.Add(column.Width > 0 ? column.Width : 80);
                // keep indices in sync with visible columns list below
            }
            node["columns"] = columns;
            node["colWidths"] = colWidths;

            JArray rows = new();
            int rowCount = Math.Min(grid.Rows.Count, 500);
            for (int r = 0; r < rowCount; r++)
            {
                DataGridViewRow row = grid.Rows[r];
                if (row.IsNewRow)
                    continue;
                JArray cells = new();
                bool[] cellChecks = null;
                List<bool> checks = new();
                foreach (DataGridViewColumn column in grid.Columns)
                {
                    if (!column.Visible)
                        continue;
                    DataGridViewCell cell = row.Cells[column.Index];
                    string text = cell.Value?.ToString() ?? "";
                    cells.Add(text);
                    checks.Add(cell is DataGridViewCheckBoxCell && (cell.Value is bool b ? b : (text.Equals("true", StringComparison.OrdinalIgnoreCase) || text == "1")));
                }
                rows.Add(cells);
                if (cellChecks == null)
                    cellChecks = new bool[0];
            }
            node["rows"] = rows;

            // checkbox flags per column
            JArray checkboxColumns = new();
            foreach (DataGridViewColumn column in grid.Columns)
            {
                if (!column.Visible)
                    continue;
                checkboxColumns.Add(column is DataGridViewCheckBoxColumn);
            }
            node["checkboxColumns"] = checkboxColumns;
            node["selectedRow"] = grid.CurrentCell?.RowIndex ?? -1;
            node["selectedColumn"] = grid.CurrentCell?.ColumnIndex ?? -1;
        }

        private static void FillListView(ListView listView, JObject node)
        {
            JArray columns = new();
            foreach (ColumnHeader col in listView.Columns)
                columns.Add(col.Text ?? "");
            node["columns"] = columns;

            JArray rows = new();
            JArray selected = new();
            int count = Math.Min(listView.Items.Count, 2000);
            for (int i = 0; i < count; i++)
            {
                ListViewItem item = listView.Items[i];
                JArray cells = new() { item.Text ?? "" };
                for (int s = 1; s < item.SubItems.Count; s++)
                    cells.Add(item.SubItems[s].Text ?? "");
                rows.Add(cells);
                if (item.Selected)
                    selected.Add(i);
            }
            node["rows"] = rows;
            node["selected"] = selected;
        }

        private static JArray SerializeTreeNodes(TreeNodeCollection nodes, int depth)
        {
            JArray arr = new();
            if (nodes == null || depth > 10)
                return arr;
            int count = Math.Min(nodes.Count, 500);
            for (int i = 0; i < count; i++)
            {
                TreeNode n = nodes[i];
                JObject obj = new()
                {
                    ["text"] = n.Text ?? "",
                    ["expanded"] = n.IsExpanded,
                    ["selected"] = n.IsSelected,
                    ["children"] = SerializeTreeNodes(n.Nodes, depth + 1)
                };
                arr.Add(obj);
            }
            return arr;
        }

        internal static Rectangle PrimaryScreenBounds => new(0, 0, 1920, 1080);

        internal static List<Rectangle> GetScreenBounds()
        {
            if (Enabled)
                return new List<Rectangle> { PrimaryScreenBounds };
            return Screen.AllScreens.Select(s => s.Bounds).ToList();
        }

        internal static List<Form> OpenForms => s_Forms.Cast<Form>().ToList();

        internal static void ClipboardText(string text)
        {
            SetClipboardText(text);
        }

        internal static void SetClipboardText(string text)
        {
            try
            {
                using System.Diagnostics.Process p = new();
                p.StartInfo = new System.Diagnostics.ProcessStartInfo
                {
                    FileName = "/usr/bin/pbcopy",
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    CreateNoWindow = true
                };
                p.Start();
                p.StandardInput.Write(text ?? "");
                p.StandardInput.Close();
                p.WaitForExit(2000);
            }
            catch (Exception e)
            {
                Utility.Logger.Debug("NativeUI clipboard error: " + e.Message);
            }
        }
    }
}
