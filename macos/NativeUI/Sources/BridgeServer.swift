import Foundation
import Darwin

final class BridgeServer {
    private var listenFD: Int32 = -1
    private var clientFD: Int32 = -1
    private var listenSource: DispatchSourceRead?
    private var clientSource: DispatchSourceRead?
    private let lock = NSLock()
    private var buffer = Data()

    var port: UInt16 = 0
    var onLine: ((String) -> Void)?
    var onConnect: (() -> Void)?
    var onDisconnect: (() -> Void)?

    func start() throws -> UInt16 {
        if listenFD >= 0 {
            return port
        }

        let fd = socket(AF_INET, SOCK_STREAM, 0)
        guard fd >= 0 else {
            throw NSError(domain: "BridgeServer", code: 1, userInfo: [NSLocalizedDescriptionKey: "socket() failed"])
        }

        var yes: Int32 = 1
        setsockopt(fd, SOL_SOCKET, SO_REUSEADDR, &yes, socklen_t(MemoryLayout<Int32>.size))

        var addr = sockaddr_in()
        addr.sin_len = UInt8(MemoryLayout<sockaddr_in>.size)
        addr.sin_family = sa_family_t(AF_INET)
        addr.sin_port = 0
        addr.sin_addr = in_addr(s_addr: inet_addr("127.0.0.1"))

        let bindResult = withUnsafePointer(to: &addr) {
            $0.withMemoryRebound(to: sockaddr.self, capacity: 1) {
                bind(fd, $0, socklen_t(MemoryLayout<sockaddr_in>.size))
            }
        }
        guard bindResult == 0 else {
            close(fd)
            throw NSError(domain: "BridgeServer", code: 2, userInfo: [NSLocalizedDescriptionKey: "bind() failed: \(errno)"])
        }
        guard listen(fd, 4) == 0 else {
            close(fd)
            throw NSError(domain: "BridgeServer", code: 3, userInfo: [NSLocalizedDescriptionKey: "listen() failed: \(errno)"])
        }

        var bound = sockaddr_in()
        var len = socklen_t(MemoryLayout<sockaddr_in>.size)
        let nameResult = withUnsafeMutablePointer(to: &bound) {
            $0.withMemoryRebound(to: sockaddr.self, capacity: 1) {
                getsockname(fd, $0, &len)
            }
        }
        guard nameResult == 0 else {
            close(fd)
            throw NSError(domain: "BridgeServer", code: 4, userInfo: [NSLocalizedDescriptionKey: "getsockname() failed: \(errno)"])
        }

        listenFD = fd
        port = UInt16(bigEndian: bound.sin_port)

        let source = DispatchSource.makeReadSource(fileDescriptor: fd, queue: DispatchQueue.global(qos: .userInitiated))
        source.setEventHandler { [weak self] in
            self?.acceptConnection()
        }
        source.setCancelHandler {
            close(fd)
        }
        listenSource = source
        source.resume()
        return port
    }

    private func acceptConnection() {
        var addr = sockaddr_in()
        var len = socklen_t(MemoryLayout<sockaddr_in>.size)
        let fd = withUnsafeMutablePointer(to: &addr) {
            $0.withMemoryRebound(to: sockaddr.self, capacity: 1) {
                accept(listenFD, $0, &len)
            }
        }
        guard fd >= 0 else { return }

        var yes: Int32 = 1
        setsockopt(fd, IPPROTO_TCP, TCP_NODELAY, &yes, socklen_t(MemoryLayout<Int32>.size))

        lock.lock()
        if clientFD >= 0 {
            close(clientFD)
            clientSource?.cancel()
        }
        clientFD = fd
        buffer.removeAll()
        lock.unlock()

        let source = DispatchSource.makeReadSource(fileDescriptor: fd, queue: DispatchQueue.global(qos: .userInitiated))
        source.setEventHandler { [weak self] in
            self?.readClient(fd)
        }
        source.setCancelHandler {
            close(fd)
        }
        lock.lock()
        clientSource = source
        lock.unlock()
        source.resume()

        DispatchQueue.main.async { [weak self] in
            self?.onConnect?()
        }
    }

    private func readClient(_ fd: Int32) {
        var chunk = [UInt8](repeating: 0, count: 65536)
        let count = read(fd, &chunk, chunk.count)
        if count <= 0 {
            connectionClosed(fd)
            return
        }
        lock.lock()
        buffer.append(contentsOf: chunk[0..<count])
        var lines: [String] = []
        while let newline = buffer.firstIndex(of: 0x0A) {
            let lineData = buffer.subdata(in: 0..<newline)
            buffer.removeSubrange(0...newline)
            if let line = String(data: lineData, encoding: .utf8), !line.isEmpty {
                lines.append(line)
            }
        }
        lock.unlock()

        for line in lines {
            DispatchQueue.main.async { [weak self] in
                self?.onLine?(line)
            }
        }
    }

    private func connectionClosed(_ fd: Int32) {
        lock.lock()
        let wasCurrent = (clientFD == fd)
        if wasCurrent {
            clientFD = -1
            clientSource?.cancel()
            clientSource = nil
        }
        lock.unlock()
        if wasCurrent {
            DispatchQueue.main.async { [weak self] in
                self?.onDisconnect?()
            }
        }
    }

    func send(_ line: String) {
        guard let data = (line + "\n").data(using: .utf8) else { return }
        lock.lock()
        let fd = clientFD
        if fd >= 0 {
            data.withUnsafeBytes { raw in
                var offset = 0
                while offset < raw.count {
                    let n = write(fd, raw.baseAddress!.advanced(by: offset), raw.count - offset)
                    if n <= 0 {
                        break
                    }
                    offset += n
                }
            }
        }
        lock.unlock()
    }

    var isConnected: Bool {
        lock.lock()
        defer { lock.unlock() }
        return clientFD >= 0
    }

    func stop() {
        lock.lock()
        if clientFD >= 0 {
            close(clientFD)
            clientFD = -1
        }
        clientSource?.cancel()
        clientSource = nil
        listenSource?.cancel()
        listenSource = nil
        listenFD = -1
        lock.unlock()
    }
}
