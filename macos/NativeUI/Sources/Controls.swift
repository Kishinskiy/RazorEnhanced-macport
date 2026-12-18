import SwiftUI
import AppKit

final class FormModel: ObservableObject {
    @Published var snapshot: FormSnapshot
    let sendAction: (ActionMessage) -> Void

    init(snapshot: FormSnapshot, sendAction: @escaping (ActionMessage) -> Void) {
        self.snapshot = snapshot
        self.sendAction = sendAction
    }

    func action(control: Int, action: String, value: JSONValue? = nil, index: Int? = nil, row: Int? = nil, col: Int? = nil) {
        sendAction(ActionMessage(form: snapshot.id, control: control, action: action, value: value, index: index, row: row, col: col))
    }
}

struct FormContentView: View {
    @ObservedObject var model: FormModel

    var body: some View {
        let snapshot = model.snapshot
        ZStack(alignment: .topLeading) {
            Color(nsColor: .windowBackgroundColor)
            ForEach(snapshot.nodes.filter { $0.visible }, id: \.id) { node in
                renderNode(node)
            }
        }
        .frame(width: max(100, CGFloat(snapshot.width)), height: max(60, CGFloat(snapshot.height)), alignment: .topLeading)
        .clipped()
    }

    @ViewBuilder
    private func renderNode(_ node: ControlNode) -> some View {
        let width = max(1, CGFloat(node.w))
        let height = max(1, CGFloat(node.h))
        nodeContent(node)
            .frame(width: width, height: height, alignment: .topLeading)
            .opacity(node.enabled ? 1.0 : 0.55)
            .position(x: CGFloat(node.x) + width / 2, y: CGFloat(node.y) + height / 2)
    }

    @ViewBuilder
    private func nodeContent(_ node: ControlNode) -> some View {
        switch node.type {
        case "Label":
            Text(node.text)
                .font(.system(size: max(9, node.fontSize ?? 11), weight: (node.bold ?? false) ? .bold : .regular))
                .foregroundColor(node.foregroundColor)
                .lineLimit(nil)
                .fixedSize(horizontal: false, vertical: true)
                .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
        case "LinkLabel":
            Button(action: { model.action(control: node.id, action: "click") }) {
                Text(node.text)
                    .font(.system(size: max(9, node.fontSize ?? 11)))
                    .foregroundColor(.accentColor)
                    .underline()
            }
            .buttonStyle(.plain)
        case "Button":
            Button(action: { model.action(control: node.id, action: "click") }) {
                Text(node.text)
                    .font(.system(size: max(9, node.fontSize ?? 11)))
                    .lineLimit(1)
                    .minimumScaleFactor(0.65)
                    .frame(maxWidth: .infinity, maxHeight: .infinity)
            }
            .buttonStyle(.bordered)
            .controlSize(.small)
            .disabled(!node.enabled)
        case "CheckBox":
            Toggle(isOn: Binding(
                get: { node.checked ?? false },
                set: { newValue in model.action(control: node.id, action: "setChecked", value: .bool(newValue)) }
            )) {
                Text(node.text)
                    .font(.system(size: max(9, node.fontSize ?? 11)))
                    .lineLimit(1)
            }
            .toggleStyle(.checkbox)
            .controlSize(.small)
            .disabled(!node.enabled)
        case "RadioButton":
            Button(action: {
                model.action(control: node.id, action: "setChecked", value: .bool(true))
            }) {
                HStack(spacing: 4) {
                    Image(systemName: (node.checked ?? false) ? "largecircle.fill.circle" : "circle")
                        .font(.system(size: 12))
                    Text(node.text)
                        .font(.system(size: max(9, node.fontSize ?? 11)))
                        .lineLimit(1)
                    Spacer(minLength: 0)
                }
            }
            .buttonStyle(.plain)
            .disabled(!node.enabled)
        case "TextBox":
            NativeTextBox(node: node, model: model)
        case "TextArea", "RichText":
            NativeTextArea(node: node, model: model)
        case "ComboBox":
            NativeComboBox(node: node, model: model)
        case "ListBox":
            NativeListBox(node: node, model: model)
        case "CheckedListBox":
            NativeCheckedListBox(node: node, model: model)
        case "TabControl":
            NativeTabBar(node: node, model: model)
        case "GroupBox":
            ZStack(alignment: .topLeading) {
                RoundedRectangle(cornerRadius: 5)
                    .stroke(Color(nsColor: .separatorColor), lineWidth: 1)
                    .padding(.top, 7)
                if !node.text.isEmpty {
                    Text(node.text)
                        .font(.system(size: max(9, node.fontSize ?? 11)))
                        .padding(.horizontal, 3)
                        .background(Color(nsColor: .windowBackgroundColor))
                        .offset(x: 8, y: 0)
                }
            }
        case "DataGridView":
            NativeDataGridView(node: node, model: model)
        case "ListView":
            NativeListView(node: node, model: model)
        case "TrackBar":
            NativeTrackBar(node: node, model: model)
        case "ProgressBar":
            NativeProgressBar(node: node)
        case "TreeView":
            NativeTreeView(node: node)
        case "PropertyGrid":
            RoundedRectangle(cornerRadius: 4)
                .stroke(Color(nsColor: .separatorColor), lineWidth: 1)
        case "PictureBox":
            Color.clear
        default:
            Color.clear
        }
    }
}

private struct NativeTextBox: View {
    let node: ControlNode
    @ObservedObject var model: FormModel
    @State private var text: String
    @FocusState private var focused: Bool

    init(node: ControlNode, model: FormModel) {
        self.node = node
        self.model = model
        _text = State(initialValue: node.text)
    }

    var body: some View {
        Group {
            if node.password == true {
                SecureField("", text: binding)
            } else if node.multiline == true {
                TextEditor(text: binding)
                    .font(.system(size: max(9, node.fontSize ?? 11)))
                    .scrollContentBackground(.hidden)
                    .background(Color(nsColor: .textBackgroundColor))
                    .overlay(RoundedRectangle(cornerRadius: 3).stroke(Color(nsColor: .separatorColor), lineWidth: 0.5))
            } else {
                TextField("", text: binding)
                    .textFieldStyle(.roundedBorder)
                    .controlSize(.small)
            }
        }
        .font(.system(size: max(9, node.fontSize ?? 11)))
        .disabled(!node.enabled)
        .focused($focused)
        .onSubmit { model.action(control: node.id, action: "leave") }
        .onChange(of: focused) { isFocused in
            if !isFocused { model.action(control: node.id, action: "leave") }
        }
        .onChange(of: node.text) { newValue in
            if newValue != text { text = newValue }
        }
    }

    private var binding: Binding<String> {
        Binding(
            get: { text },
            set: { newValue in
                text = newValue
                model.action(control: node.id, action: "setText", value: .string(newValue))
            }
        )
    }
}

private struct NativeTextArea: View {
    let node: ControlNode
    @ObservedObject var model: FormModel
    @State private var text: String
    @FocusState private var focused: Bool

    init(node: ControlNode, model: FormModel) {
        self.node = node
        self.model = model
        _text = State(initialValue: node.text)
    }

    var body: some View {
        TextEditor(text: Binding(
            get: { text },
            set: { newValue in
                text = newValue
                model.action(control: node.id, action: "setText", value: .string(newValue))
            }
        ))
        .font(.system(size: max(10, node.fontSize ?? 12), design: .monospaced))
        .scrollContentBackground(.hidden)
        .background(Color(nsColor: .textBackgroundColor))
        .disabled(node.readOnly == true)
        .focused($focused)
        .onChange(of: node.text) { newValue in
            if newValue != text { text = newValue }
        }
        .onChange(of: focused) { isFocused in
            if !isFocused { model.action(control: node.id, action: "leave") }
        }
    }
}

private struct NativeComboBox: View {
    let node: ControlNode
    @ObservedObject var model: FormModel

    var body: some View {
        let items = node.items ?? []
        if items.isEmpty {
            Color.clear
        } else {
            Picker("", selection: Binding(
                get: { min(max(0, node.selectedIndex ?? 0), max(0, items.count - 1)) },
                set: { value in model.action(control: node.id, action: "setSelectedIndex", value: .int(value)) }
            )) {
                ForEach(Array(items.enumerated()), id: \.offset) { idx, item in
                    Text(item).tag(idx)
                }
            }
            .labelsHidden()
            .pickerStyle(.menu)
            .controlSize(.small)
            .disabled(!node.enabled)
        }
    }
}

private struct NativeListBox: View {
    let node: ControlNode
    @ObservedObject var model: FormModel

    var body: some View {
        let items = node.items ?? []
        ScrollView {
            LazyVStack(alignment: .leading, spacing: 0) {
                ForEach(Array(items.enumerated()), id: \.offset) { idx, item in
                    Text(item)
                        .font(.system(size: max(9, node.fontSize ?? 11)))
                        .lineLimit(1)
                        .frame(maxWidth: .infinity, alignment: .leading)
                        .padding(.horizontal, 3)
                        .padding(.vertical, 1)
                        .background((node.selectedIndex == idx) ? Color.accentColor.opacity(0.35) : Color.clear)
                        .contentShape(Rectangle())
                        .onTapGesture {
                            model.action(control: node.id, action: "setSelectedIndex", value: .int(idx))
                        }
                }
            }
        }
        .background(Color(nsColor: .textBackgroundColor))
        .overlay(RoundedRectangle(cornerRadius: 3).stroke(Color(nsColor: .separatorColor), lineWidth: 0.5))
    }
}

private struct NativeCheckedListBox: View {
    let node: ControlNode
    @ObservedObject var model: FormModel

    var body: some View {
        let items = node.items ?? []
        let checks = node.checkedItems ?? []
        ScrollView {
            LazyVStack(alignment: .leading, spacing: 1) {
                ForEach(Array(items.enumerated()), id: \.offset) { idx, item in
                    Toggle(isOn: Binding(
                        get: { idx < checks.count ? checks[idx] : false },
                        set: { newValue in model.action(control: node.id, action: "setItemChecked", value: .bool(newValue), index: idx) }
                    )) {
                        Text(item).font(.system(size: max(9, node.fontSize ?? 11))).lineLimit(1)
                    }
                    .toggleStyle(.checkbox)
                    .controlSize(.small)
                }
            }
            .padding(3)
        }
        .background(Color(nsColor: .textBackgroundColor))
        .overlay(RoundedRectangle(cornerRadius: 3).stroke(Color(nsColor: .separatorColor), lineWidth: 0.5))
    }
}

private struct NativeTabBar: View {
    let node: ControlNode
    @ObservedObject var model: FormModel

    var body: some View {
        let tabs = node.tabs ?? []
        HStack(spacing: 0) {
            ForEach(Array(tabs.enumerated()), id: \.offset) { idx, title in
                Button(action: {
                    model.action(control: node.id, action: "setSelectedIndex", value: .int(idx))
                }) {
                    Text(title)
                        .font(.system(size: 11))
                        .lineLimit(1)
                        .padding(.horizontal, 8)
                        .padding(.vertical, 3)
                        .background((node.selectedIndex == idx) ? Color(nsColor: .controlBackgroundColor) : Color(nsColor: .windowBackgroundColor))
                        .overlay(Rectangle().stroke(Color(nsColor: .separatorColor), lineWidth: 0.5))
                }
                .buttonStyle(.plain)
            }
            Spacer(minLength: 0)
        }
        .frame(maxWidth: .infinity, maxHeight: .infinity, alignment: .topLeading)
    }
}

private struct NativeDataGridView: View {
    let node: ControlNode
    @ObservedObject var model: FormModel

    var body: some View {
        let columns = node.columns ?? []
        let widths = node.colWidths ?? columns.map { _ in 80 }
        let rows = node.rows ?? []
        let checkboxCols = node.checkboxColumns ?? []
        ScrollView([.horizontal, .vertical]) {
            VStack(alignment: .leading, spacing: 0) {
                HStack(spacing: 0) {
                    ForEach(Array(columns.enumerated()), id: \.offset) { idx, header in
                        Text(header)
                            .font(.system(size: 10, weight: .semibold))
                            .lineLimit(1)
                            .padding(.horizontal, 3)
                            .frame(width: CGFloat(idx < widths.count ? widths[idx] : 80), height: 20, alignment: .leading)
                            .background(Color(nsColor: .controlBackgroundColor))
                            .overlay(Rectangle().stroke(Color(nsColor: .separatorColor), lineWidth: 0.3))
                    }
                }
                ForEach(Array(rows.enumerated()), id: \.offset) { rowIdx, row in
                    HStack(spacing: 0) {
                        ForEach(Array(row.enumerated()), id: \.offset) { colIdx, value in
                            if colIdx < checkboxCols.count && checkboxCols[colIdx] {
                                Toggle("", isOn: Binding(
                                    get: { value.lowercased() == "true" || value == "1" },
                                    set: { newValue in
                                        model.action(control: node.id, action: "setCellChecked", value: .bool(newValue), row: rowIdx, col: colIdx)
                                    }
                                ))
                                .toggleStyle(.checkbox)
                                .controlSize(.small)
                                .frame(width: CGFloat(colIdx < widths.count ? widths[colIdx] : 80), height: 20)
                                .overlay(Rectangle().stroke(Color(nsColor: .separatorColor).opacity(0.5), lineWidth: 0.3))
                            } else {
                                NativeGridCell(value: value, width: CGFloat(colIdx < widths.count ? widths[colIdx] : 80), row: rowIdx, col: colIdx, node: node, model: model)
                            }
                        }
                    }
                    .background((node.selectedRow == rowIdx) ? Color.accentColor.opacity(0.08) : Color.clear)
                }
            }
        }
        .background(Color(nsColor: .textBackgroundColor))
        .overlay(RoundedRectangle(cornerRadius: 3).stroke(Color(nsColor: .separatorColor), lineWidth: 0.5))
    }
}

private struct NativeGridCell: View {
    let value: String
    let width: CGFloat
    let row: Int
    let col: Int
    let node: ControlNode
    @ObservedObject var model: FormModel
    @State private var text: String

    init(value: String, width: CGFloat, row: Int, col: Int, node: ControlNode, model: FormModel) {
        self.value = value
        self.width = width
        self.row = row
        self.col = col
        self.node = node
        self.model = model
        _text = State(initialValue: value)
    }

    var body: some View {
        TextField("", text: Binding(
            get: { text },
            set: { newValue in
                text = newValue
                model.action(control: node.id, action: "setCell", value: .string(newValue), row: row, col: col)
            }
        ))
        .textFieldStyle(.plain)
        .font(.system(size: 10))
        .padding(.horizontal, 2)
        .frame(width: width, height: 20, alignment: .leading)
        .overlay(Rectangle().stroke(Color(nsColor: .separatorColor).opacity(0.5), lineWidth: 0.3))
        .onChange(of: value) { newValue in
            if newValue != text { text = newValue }
        }
    }
}

private struct NativeListView: View {
    let node: ControlNode
    @ObservedObject var model: FormModel

    var body: some View {
        let columns = node.columns ?? []
        let rows = node.rows ?? []
        let selected = Set(node.selected ?? [])
        ScrollView([.horizontal, .vertical]) {
            VStack(alignment: .leading, spacing: 0) {
                if !columns.isEmpty {
                    HStack(spacing: 0) {
                        ForEach(Array(columns.enumerated()), id: \.offset) { idx, title in
                            Text(title)
                                .font(.system(size: 10, weight: .semibold))
                                .frame(width: 100, height: 20, alignment: .leading)
                                .padding(.horizontal, 2)
                                .background(Color(nsColor: .controlBackgroundColor))
                                .overlay(Rectangle().stroke(Color(nsColor: .separatorColor), lineWidth: 0.3))
                        }
                    }
                }
                ForEach(Array(rows.enumerated()), id: \.offset) { rowIdx, cells in
                    HStack(spacing: 0) {
                        ForEach(Array(cells.enumerated()), id: \.offset) { _, cell in
                            Text(cell)
                                .font(.system(size: 10))
                                .lineLimit(1)
                                .frame(width: 100, height: 18, alignment: .leading)
                                .padding(.horizontal, 2)
                                .overlay(Rectangle().stroke(Color(nsColor: .separatorColor).opacity(0.3), lineWidth: 0.3))
                        }
                    }
                    .background(selected.contains(rowIdx) ? Color.accentColor.opacity(0.25) : Color.clear)
                    .contentShape(Rectangle())
                    .onTapGesture {
                        model.action(control: node.id, action: "selectListView", value: .int(rowIdx))
                    }
                    .simultaneousGesture(TapGesture(count: 2).onEnded {
                        model.action(control: node.id, action: "activate", value: .int(rowIdx))
                    })
                }
            }
        }
        .background(Color(nsColor: .textBackgroundColor))
        .overlay(RoundedRectangle(cornerRadius: 3).stroke(Color(nsColor: .separatorColor), lineWidth: 0.5))
    }
}

private struct NativeTrackBar: View {
    let node: ControlNode
    @ObservedObject var model: FormModel

    var body: some View {
        let lo = Double(node.min ?? 0)
        let hi = Double(max((node.max ?? 100), (node.min ?? 0) + 1))
        Slider(value: Binding(
            get: { min(max(lo, Double(node.value ?? Int(lo))), hi) },
            set: { newValue in model.action(control: node.id, action: "setValue", value: .int(Int(newValue.rounded()))) }
        ), in: lo...hi)
        .controlSize(.small)
        .disabled(!node.enabled)
    }
}

private struct NativeProgressBar: View {
    let node: ControlNode

    var body: some View {
        let lo = Double(node.min ?? 0)
        let hi = Double(max(node.max ?? 100, Int(lo) + 1))
        let val = Double(node.value ?? 0)
        ProgressView(value: min(max(lo, val), hi), total: hi)
            .progressViewStyle(.linear)
            .controlSize(.small)
    }
}

private struct NativeTreeView: View {
    let node: ControlNode

    private func flatten(_ items: [TreeNodeData], depth: Int) -> [(Int, String)] {
        var result: [(Int, String)] = []
        for item in items {
            result.append((result.count, String(repeating: "  ", count: depth) + item.text))
            result.append(contentsOf: flatten(item.children ?? [], depth: depth + 1))
        }
        return result
    }

    var body: some View {
        let rows = flatten(node.tree ?? [], depth: 0)
        ScrollView {
            VStack(alignment: .leading, spacing: 1) {
                ForEach(rows, id: \.0) { row in
                    Text(row.1)
                        .font(.system(size: 11))
                        .lineLimit(1)
                        .frame(maxWidth: .infinity, alignment: .leading)
                }
            }
            .padding(3)
        }
        .background(Color(nsColor: .textBackgroundColor))
        .overlay(RoundedRectangle(cornerRadius: 3).stroke(Color(nsColor: .separatorColor), lineWidth: 0.5))
    }
}
