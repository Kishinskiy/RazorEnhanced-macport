import AppKit
import SwiftUI
import UniformTypeIdentifiers

final class LauncherModel: ObservableObject {
    let pluginDirectory: URL
    let profilesFile: URL
    let pluginExecutable: URL

    @Published var shards: [ShardConfig] = []
    @Published var selectedIndex: Int = 0
    @Published var running: Bool = false
    @Published var statusText: String = "Ready"

    private var allowBeta = false
    private var showLauncher = true

    init() {
        let exe = Bundle.main.executableURL ?? URL(fileURLWithPath: CommandLine.arguments[0])
        pluginDirectory = exe.deletingLastPathComponent()
        pluginExecutable = pluginDirectory.appendingPathComponent("RazorEnhanced.exe")
        profilesFile = pluginDirectory.appendingPathComponent("Profiles").appendingPathComponent("RazorEnhanced.shards")
        loadShards()
    }

    var selectedShard: ShardConfig? {
        guard selectedIndex >= 0 && selectedIndex < shards.count else { return nil }
        return shards[selectedIndex]
    }

    func loadShards() {
        guard let data = try? Data(contentsOf: profilesFile),
              let file = try? JSONDecoder().decode(AllShardsFile.self, from: data) else {
            shards = []
            return
        }
        allowBeta = file.AllowBeta
        showLauncher = file.ShowLauncher
        shards = file.Shards.values.sorted { $0.Description.localizedCaseInsensitiveCompare($1.Description) == .orderedAscending }
        if let idx = shards.firstIndex(where: { $0.Selected }) {
            selectedIndex = idx
        } else if !shards.isEmpty {
            selectedIndex = 0
            shards[0].Selected = true
        } else {
            selectedIndex = -1
        }
    }

    func saveShards() {
        var dict: [String: ShardConfig] = [:]
        for shard in shards {
            dict[shard.Description] = shard
        }
        let file = AllShardsFile(AllowBeta: allowBeta, ShowLauncher: showLauncher, Shards: dict)
        do {
            try FileManager.default.createDirectory(at: profilesFile.deletingLastPathComponent(), withIntermediateDirectories: true)
            let encoder = JSONEncoder()
            encoder.outputFormatting = [.prettyPrinted, .sortedKeys]
            let data = try encoder.encode(file)
            try data.write(to: profilesFile, options: .atomic)
        } catch {
            statusText = "Failed to save shards: \(error.localizedDescription)"
        }
    }

    func updateSelected(_ update: (inout ShardConfig) -> Void) {
        guard selectedIndex >= 0 && selectedIndex < shards.count else { return }
        update(&shards[selectedIndex])
        saveShards()
    }

    func selectShard(_ index: Int) {
        guard index >= 0 && index < shards.count else { return }
        selectedIndex = index
        for i in shards.indices {
            shards[i].Selected = (i == index)
        }
        saveShards()
    }

    func addShard(named name: String) {
        let trimmed = name.trimmingCharacters(in: .whitespacesAndNewlines)
        let finalName = trimmed.isEmpty ? "New Shard" : trimmed
        if shards.contains(where: { $0.Description.caseInsensitiveCompare(finalName) == .orderedSame }) {
            statusText = "Shard already exists"
            return
        }
        let cuo = resolveClassicUO("/Applications/ClassicUO") ?? "/Applications/ClassicUO/ClassicUO.bin.osx"
        let uo = defaultUOFolder()
        var shard = ShardConfig(Description: finalName,
                                ClientPath: (uo as NSString).appendingPathComponent("client.exe"),
                                CUOClient: cuo,
                                ClientFolder: uo,
                                Host: "127.0.0.1",
                                Port: 2593,
                                PatchEnc: true,
                                OSIEnc: false,
                                Selected: true)
        for i in shards.indices {
            shards[i].Selected = false
        }
        shards.append(shard)
        selectedIndex = shards.count - 1
        saveShards()
        _ = shard
    }

    func removeSelectedShard() {
        guard selectedIndex >= 0 && selectedIndex < shards.count else { return }
        shards.remove(at: selectedIndex)
        if shards.isEmpty {
            selectedIndex = -1
        } else {
            selectedIndex = min(selectedIndex, shards.count - 1)
            for i in shards.indices {
                shards[i].Selected = (i == selectedIndex)
            }
        }
        saveShards()
    }

    func defaultUOFolder() -> String {
        let home = NSHomeDirectory()
        let candidates = [
            (home as NSString).appendingPathComponent("UOClassic"),
            (home as NSString).appendingPathComponent("uo"),
            (home as NSString).appendingPathComponent("UO")
        ]
        for dir in candidates {
            if FileManager.default.fileExists(atPath: (dir as NSString).appendingPathComponent("client.exe")) ||
               FileManager.default.fileExists(atPath: (dir as NSString).appendingPathComponent("tiledata.mul")) {
                return dir
            }
        }
        return candidates[0]
    }

    func resolveClassicUO(_ configured: String) -> String? {
        func binary(in dir: String) -> String? {
            for name in ["ClassicUO.bin.osx", "ClassicUO.bin.x86_64"] {
                let candidate = (dir as NSString).appendingPathComponent(name)
                if FileManager.default.isExecutableFile(atPath: candidate) {
                    return candidate
                }
            }
            return nil
        }
        let value = configured.trimmingCharacters(in: .whitespacesAndNewlines)
        if !value.isEmpty {
            var isDir: ObjCBool = false
            if FileManager.default.fileExists(atPath: value, isDirectory: &isDir) {
                if isDir.boolValue {
                    if let b = binary(in: value) { return b }
                } else {
                    let name = (value as NSString).lastPathComponent
                    if name == "ClassicUO.bin.osx" || name == "ClassicUO.bin.x86_64" {
                        return value
                    }
                    if let b = binary(in: (value as NSString).deletingLastPathComponent) {
                        return b
                    }
                    return value
                }
            }
        }
        for dir in ["/Applications/ClassicUO", NSHomeDirectory() + "/Applications/ClassicUO", NSHomeDirectory() + "/ClassicUO"] {
            if let b = binary(in: dir) { return b }
        }
        return nil
    }

    func launch() {
        guard !running else { return }
        guard var shard = selectedShard else {
            showAlert("No shard selected", "Add or select a shard first.")
            return
        }
        guard let cuoBinary = resolveClassicUO(shard.CUOClient) else {
            showAlert("ClassicUO not found", "Unable to find ClassicUO.bin.osx. Please select the ClassicUO path.")
            return
        }
        guard FileManager.default.fileExists(atPath: shard.ClientFolder) else {
            showAlert("UO folder not found", "Ultima Online folder does not exist:\n\(shard.ClientFolder)")
            return
        }
        guard FileManager.default.fileExists(atPath: pluginExecutable.path) else {
            showAlert("Razor Enhanced plugin missing", "RazorEnhanced.exe was not found in the app bundle:\n\(pluginExecutable.path)")
            return
        }
        shard.CUOClient = cuoBinary
        shard.ClientPath = (shard.ClientFolder as NSString).appendingPathComponent("client.exe")
        shard.Selected = true
        if selectedIndex >= 0 && selectedIndex < shards.count {
            shards[selectedIndex] = shard
            saveShards()
        }

        if let delegate = NSApp.delegate as? AppDelegate {
            delegate.startGame(shard: shard)
        }
    }

    func showAlert(_ title: String, _ message: String) {
        let alert = NSAlert()
        alert.messageText = title
        alert.informativeText = message
        alert.alertStyle = .warning
        alert.addButton(withTitle: "OK")
        alert.runModal()
    }
}

struct LauncherView: View {
    @ObservedObject var model: LauncherModel

    var body: some View {
        VStack(alignment: .leading, spacing: 12) {
            GroupBox(label: Text("Shard Selection").font(.headline)) {
                HStack(spacing: 8) {
                    Text("Shard:")
                    Picker("", selection: Binding(
                        get: { model.selectedIndex },
                        set: { model.selectShard($0) }
                    )) {
                        ForEach(Array(model.shards.enumerated()), id: \.offset) { idx, shard in
                            Text(shard.Description).tag(idx)
                        }
                    }
                    .labelsHidden()
                    Spacer()
                    Button("Add") { promptAddShard() }
                    Button("Remove") { model.removeSelectedShard() }
                        .disabled(model.selectedShard == nil)
                }
                .padding(4)
            }

            GroupBox(label: Text("Shard Config").font(.headline)) {
                Grid(alignment: .leading, horizontalSpacing: 8, verticalSpacing: 8) {
                    GridRow {
                        Text("UO Folder:")
                        HStack {
                            Text(model.selectedShard?.ClientFolder ?? "")
                                .foregroundColor(.secondary)
                                .lineLimit(1)
                                .truncationMode(.middle)
                            Spacer()
                            Button("Choose…") { chooseUOFolder() }
                        }
                    }
                    GridRow {
                        Text("ClassicUO:")
                        HStack {
                            Text(model.selectedShard?.CUOClient ?? "")
                                .foregroundColor(.secondary)
                                .lineLimit(1)
                                .truncationMode(.middle)
                            Spacer()
                            Button("Choose…") { chooseClassicUO() }
                        }
                    }
                    GridRow {
                        Text("Server Address:")
                        HStack {
                            TextField("", text: Binding(
                                get: { model.selectedShard?.Host ?? "" },
                                set: { newValue in model.updateSelected { $0.Host = newValue } }
                            ))
                            .textFieldStyle(.roundedBorder)
                            Text("Port:")
                            TextField("", value: Binding(
                                get: { Int(model.selectedShard?.Port ?? 2593) },
                                set: { newValue in model.updateSelected { $0.Port = UInt32(max(1, newValue)) } }
                            ), formatter: NumberFormatter())
                            .textFieldStyle(.roundedBorder)
                            .frame(width: 64)
                        }
                    }
                    GridRow {
                        Text("Encryption:")
                        HStack {
                            Toggle("Patch client encryption", isOn: Binding(
                                get: { model.selectedShard?.PatchEnc ?? true },
                                set: { newValue in model.updateSelected { $0.PatchEnc = newValue } }
                            ))
                            Toggle("Use OSI Encryption", isOn: Binding(
                                get: { model.selectedShard?.OSIEnc ?? false },
                                set: { newValue in model.updateSelected { $0.OSIEnc = newValue } }
                            ))
                        }
                    }
                }
                .padding(6)
            }

            HStack {
                Text(model.statusText)
                    .font(.caption)
                    .foregroundColor(.secondary)
                Spacer()
                Button("Launch ClassicUO") { model.launch() }
                    .keyboardShortcut(.defaultAction)
                    .disabled(model.running || model.selectedShard == nil)
                Button("Exit") { NSApp.terminate(nil) }
                    .keyboardShortcut(.cancelAction)
            }
        }
        .padding(14)
        .frame(minWidth: 470, minHeight: 310, alignment: .topLeading)
    }

    private func promptAddShard() {
        let alert = NSAlert()
        alert.messageText = "Add Shard"
        alert.informativeText = "Enter a name for the new shard:"
        alert.addButton(withTitle: "Add")
        alert.addButton(withTitle: "Cancel")
        let field = NSTextField(frame: NSRect(x: 0, y: 0, width: 220, height: 24))
        field.placeholderString = "New Shard"
        alert.accessoryView = field
        alert.window.initialFirstResponder = field
        if alert.runModal() == .alertFirstButtonReturn {
            model.addShard(named: field.stringValue)
        }
    }

    private func chooseUOFolder() {
        let panel = NSOpenPanel()
        panel.canChooseDirectories = true
        panel.canChooseFiles = false
        panel.allowsMultipleSelection = false
        panel.prompt = "Select"
        if let current = model.selectedShard?.ClientFolder, FileManager.default.fileExists(atPath: current) {
            panel.directoryURL = URL(fileURLWithPath: current)
        }
        if panel.runModal() == .OK, let url = panel.url {
            model.updateSelected {
                $0.ClientFolder = url.path
                $0.ClientPath = url.path + "/client.exe"
            }
        }
    }

    private func chooseClassicUO() {
        let panel = NSOpenPanel()
        panel.canChooseDirectories = true
        panel.canChooseFiles = true
        panel.allowsMultipleSelection = false
        panel.prompt = "Select"
        if let current = model.selectedShard?.CUOClient, !current.isEmpty {
            let dir = (current as NSString).deletingLastPathComponent
            if FileManager.default.fileExists(atPath: dir) {
                panel.directoryURL = URL(fileURLWithPath: dir)
            }
        }
        if panel.runModal() == .OK, let url = panel.url {
            var path = url.path
            var isDir: ObjCBool = false
            if FileManager.default.fileExists(atPath: path, isDirectory: &isDir), isDir.boolValue {
                if let binary = model.resolveClassicUO(path) {
                    path = binary
                }
            }
            model.updateSelected { $0.CUOClient = path }
        }
    }
}
