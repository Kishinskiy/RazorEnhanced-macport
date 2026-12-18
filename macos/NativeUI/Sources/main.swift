import AppKit
import SwiftUI


struct CloseFormMessage: Codable {
    let type: String
    let form: Int
}

final class AppDelegate: NSObject, NSApplicationDelegate {
    var launcherWindow: NSWindow!
    var launcherModel: LauncherModel!
    var server: BridgeServer?
    var gameProcess: Process?
    var formWindows: [Int: FormWindowController] = [:]
    private var didActivateForForms = false

    func applicationDidFinishLaunching(_ notification: Notification) {
        NSApp.setActivationPolicy(.regular)
        setupMenu()
        launcherModel = LauncherModel()
        showLauncherWindow()
        NSApp.activate(ignoringOtherApps: true)
        if CommandLine.arguments.contains("--launch") {
            DispatchQueue.main.async { [weak self] in
                self?.launcherModel.launch()
            }
        }
    }

    func applicationShouldTerminateAfterLastWindowClosed(_ sender: NSApplication) -> Bool {
        false
    }

    func applicationShouldHandleReopen(_ sender: NSApplication, hasVisibleWindows flag: Bool) -> Bool {
        if !flag {
            showLauncherWindow()
        }
        return true
    }

    func applicationWillTerminate(_ notification: Notification) {
        server?.stop()
        if let process = gameProcess, process.isRunning {
            process.terminate()
        }
    }

    private func setupMenu() {
        let mainMenu = NSMenu()
        let appMenuItem = NSMenuItem()
        mainMenu.addItem(appMenuItem)
        let appMenu = NSMenu()
        appMenu.addItem(withTitle: "Show Launcher", action: #selector(showLauncherAction), keyEquivalent: "l")
        appMenu.addItem(NSMenuItem.separator())
        appMenu.addItem(withTitle: "Quit Razor Enhanced", action: #selector(NSApplication.terminate(_:)), keyEquivalent: "q")
        appMenuItem.submenu = appMenu
        NSApp.mainMenu = mainMenu
    }

    @objc private func showLauncherAction() {
        showLauncherWindow()
    }

    func showLauncherWindow() {
        if launcherWindow == nil {
            let rect = NSRect(x: 0, y: 0, width: 520, height: 360)
            let window = NSWindow(contentRect: rect, styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
            window.title = "Razor Enhanced Launcher"
            window.isReleasedWhenClosed = false
            window.center()
            window.contentView = NSHostingView(rootView: LauncherView(model: launcherModel))
            launcherWindow = window
        }
        launcherWindow.makeKeyAndOrderFront(nil)
    }

    func startGame(shard: ShardConfig) {
        if gameProcess?.isRunning == true {
            return
        }
        formWindows.values.forEach { $0.closeFromPlugin() }
        formWindows.removeAll()
        didActivateForForms = false
        server?.stop()

        let bridge = BridgeServer()
        bridge.onLine = { [weak self] line in
            self?.handleLine(line)
        }
        bridge.onDisconnect = { [weak self] in
            self?.handleDisconnect()
        }
        bridge.onConnect = { [weak self] in
            self?.launcherModel.statusText = "Connected to Razor Enhanced"
        }
        do {
            let port = try bridge.start()
            server = bridge
            launcherModel.statusText = "Launching ClassicUO..."
            launcherModel.running = true

            guard let cuoBinary = launcherModel.resolveClassicUO(shard.CUOClient),
                  let pluginDir = launcherModel?.pluginDirectory else {
                launcherModel.statusText = "ClassicUO not found"
                launcherModel.running = false
                bridge.stop()
                return
            }

            let cuoDir = (cuoBinary as NSString).deletingLastPathComponent
            let pluginExe = (pluginDir.path as NSString).appendingPathComponent("RazorEnhanced.exe")

            let process = Process()
            process.executableURL = URL(fileURLWithPath: cuoBinary)
            process.currentDirectoryURL = URL(fileURLWithPath: cuoDir)
            process.arguments = [
                "-ip", shard.Host,
                "-port", String(shard.Port),
                "-uopath", shard.ClientFolder,
                "-no_server_ping",
                "-encryption", shard.OSIEnc ? "5" : "0",
                "-plugins", pluginExe
            ]
            var env = ProcessInfo.processInfo.environment
            env.removeValue(forKey: "MONO_MWF_MAC_FORCE_X11")
            env.removeValue(forKey: "DISPLAY")
            env["RAZOR_NATIVE_UI"] = "1"
            env["RAZOR_UI_PORT"] = String(port)

            let monoconfig = (cuoDir as NSString).appendingPathComponent("monoconfig")
            if FileManager.default.fileExists(atPath: monoconfig) {
                env["MONO_CONFIG"] = monoconfig
            } else {
                env.removeValue(forKey: "MONO_CONFIG")
            }

            var dyld: [String] = [pluginDir.path, "/Library/Frameworks/Mono.framework/Versions/Current/lib", "/usr/local/lib", "/usr/lib"]
            if let existing = env["DYLD_FALLBACK_LIBRARY_PATH"], !existing.isEmpty {
                dyld.append(existing)
            }
            env["DYLD_FALLBACK_LIBRARY_PATH"] = dyld.joined(separator: ":")

            // Keep the plugin able to find its bundled stock libgdiplus.0.dylib
            let bundledGdiplus = pluginDir.appendingPathComponent("libgdiplus.0.dylib")
            if !FileManager.default.fileExists(atPath: bundledGdiplus.path) {
                if let monoGdiplus = ["/Library/Frameworks/Mono.framework/Versions/Current/lib/libgdiplus.0.dylib"].first(where: { FileManager.default.fileExists(atPath: $0) }) {
                    try? FileManager.default.copyItem(atPath: monoGdiplus, toPath: bundledGdiplus.path)
                }
            }

            process.environment = env
            process.terminationHandler = { [weak self] _ in
                DispatchQueue.main.async {
                    self?.handleDisconnect()
                }
            }
            try process.run()
            gameProcess = process
            launcherWindow.orderOut(nil)
        } catch {
            launcherModel.statusText = "Launch failed: \(error.localizedDescription)"
            launcherModel.running = false
            bridge.stop()
            server = nil
            launcherModel.showAlert("Launch failed", error.localizedDescription)
        }
    }

    private func handleDisconnect() {
        guard launcherModel.running || !formWindows.isEmpty else { return }
        formWindows.values.forEach { $0.closeFromPlugin() }
        formWindows.removeAll()
        launcherModel.running = false
        launcherModel.statusText = "Ready"
        server?.stop()
        server = nil
        gameProcess = nil
        if !launcherModel.running {
            showLauncherWindow()
            NSApp.activate(ignoringOtherApps: true)
        }
    }

    private func handleLine(_ line: String) {
        guard let data = line.data(using: .utf8),
              let object = try? JSONSerialization.jsonObject(with: data) as? [String: Any],
              let type = object["type"] as? String else {
            return
        }

        if type == "form" {
            guard let snapshot = try? JSONDecoder().decode(FormSnapshot.self, from: data) else {
                return
            }
            if let controller = formWindows[snapshot.id] {
                controller.update(snapshot)
            } else {
                let controller = FormWindowController(snapshot: snapshot, server: server!)
                formWindows[snapshot.id] = controller
                if !didActivateForForms {
                    didActivateForForms = true
                    NSApp.activate(ignoringOtherApps: true)
                }
                launcherWindow.orderOut(nil)
            }
        } else if type == "closeForm" {
            guard let msg = try? JSONDecoder().decode(CloseFormMessage.self, from: data) else {
                return
            }
            if let controller = formWindows.removeValue(forKey: msg.form) {
                controller.closeFromPlugin()
            }
        } else if type == "hello" {
            launcherModel.statusText = "Connected to Razor Enhanced"
        }
    }
}

let app = NSApplication.shared
let appDelegate = AppDelegate()
app.delegate = appDelegate
app.setActivationPolicy(.regular)
app.run()
