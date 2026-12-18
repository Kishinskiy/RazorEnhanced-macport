import AppKit
import SwiftUI

final class FormWindowController: NSObject, NSWindowDelegate {
    let formId: Int
    let model: FormModel
    let window: NSWindow
    private let server: BridgeServer
    private var closingFromPlugin = false
    private var lastTitle = ""
    private var lastVisible: Bool?
    private var initialSized = false
    private var resizeWorkItem: DispatchWorkItem?
    private var moveWorkItem: DispatchWorkItem?

    init(snapshot: FormSnapshot, server: BridgeServer) {
        self.formId = snapshot.id
        self.server = server
        self.model = FormModel(snapshot: snapshot) { message in
            let encoder = JSONEncoder()
            if let data = try? encoder.encode(message), let line = String(data: data, encoding: .utf8) {
                server.send(line)
            }
        }

        var styleMask: NSWindow.StyleMask = [.titled]
        if snapshot.controlBox {
            styleMask.insert(.closable)
            styleMask.insert(.miniaturizable)
        }
        if snapshot.resizable {
            styleMask.insert(.resizable)
        }

        let width = max(120, snapshot.width)
        let height = max(80, snapshot.height)
        let screen = NSScreen.main?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1440, height: 900)
        var originX = screen.midX - CGFloat(width) / 2
        var originY = screen.midY - CGFloat(height) / 2
        if snapshot.x != 0 || snapshot.y != 0 {
            originX = CGFloat(snapshot.x)
            originY = screen.maxY - CGFloat(snapshot.y) - CGFloat(height)
            if originY < screen.minY || originY > screen.maxY - 40 {
                originY = screen.midY - CGFloat(height) / 2
            }
        }

        let rect = NSRect(x: originX, y: originY, width: CGFloat(width), height: CGFloat(height))
        let window = NSWindow(contentRect: rect, styleMask: styleMask, backing: .buffered, defer: false)
        self.window = window
        super.init()

        window.title = snapshot.title
        lastTitle = snapshot.title
        window.isReleasedWhenClosed = false
        window.delegate = self
        window.level = snapshot.topMost ? .floating : (snapshot.modal ? .modalPanel : .normal)
        window.alphaValue = CGFloat(max(0.1, min(1.0, snapshot.opacity)))
        window.minSize = NSSize(width: 120, height: 80)
        window.contentView = NSHostingView(rootView: FormContentView(model: model))
        initialSized = true
        lastVisible = snapshot.visible
        if snapshot.visible {
            if snapshot.modal {
                window.makeKeyAndOrderFront(nil)
                window.orderFrontRegardless()
            } else {
                window.makeKeyAndOrderFront(nil)
            }
        }
    }

    func update(_ snapshot: FormSnapshot) {
        let titleChanged = snapshot.title != lastTitle
        let visibilityChanged = snapshot.visible != lastVisible
        model.snapshot = snapshot
        if titleChanged {
            lastTitle = snapshot.title
            window.title = snapshot.title
        }
        window.level = snapshot.topMost ? .floating : (snapshot.modal ? .modalPanel : .normal)
        window.alphaValue = CGFloat(max(0.1, min(1.0, snapshot.opacity)))

        if visibilityChanged {
            lastVisible = snapshot.visible
            if snapshot.visible {
                if snapshot.modal {
                    window.makeKeyAndOrderFront(nil)
                    window.orderFrontRegardless()
                } else {
                    window.makeKeyAndOrderFront(nil)
                }
            } else {
                window.orderOut(nil)
            }
        }
    }

    func closeFromPlugin() {
        closingFromPlugin = true
        window.delegate = nil
        window.close()
    }

    func windowShouldClose(_ sender: NSWindow) -> Bool {
        if closingFromPlugin {
            return true
        }
        let message = ActionMessage(form: formId, control: formId, action: "close", value: nil, index: nil, row: nil, col: nil)
        if let data = try? JSONEncoder().encode(message), let line = String(data: data, encoding: .utf8) {
            server.send(line)
        }
        return false
    }

    func windowDidMove(_ notification: Notification) {
        moveWorkItem?.cancel()
        let item = DispatchWorkItem { [weak self] in
            self?.sendFrameUpdate()
        }
        moveWorkItem = item
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.15, execute: item)
    }

    func windowDidEndLiveResize(_ notification: Notification) {
        resizeWorkItem?.cancel()
        let item = DispatchWorkItem { [weak self] in
            self?.sendFrameUpdate()
        }
        resizeWorkItem = item
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.1, execute: item)
    }

    private func sendFrameUpdate() {
        let content = window.contentRect(forFrameRect: window.frame)
        let screen = window.screen?.visibleFrame ?? NSScreen.main?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1440, height: 900)
        let pluginY = Int(screen.maxY - window.frame.maxY)
        let message = ResizeMessage(form: formId, x: Int(window.frame.minX), y: pluginY, width: Int(content.width), height: Int(content.height))
        if let data = try? JSONEncoder().encode(message), let line = String(data: data, encoding: .utf8) {
            server.send(line)
        }
    }
}
