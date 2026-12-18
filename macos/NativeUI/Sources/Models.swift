import Foundation
import SwiftUI

struct FormSnapshot: Codable, Identifiable {
    let type: String
    let id: Int
    var title: String
    var x: Int
    var y: Int
    var width: Int
    var height: Int
    var visible: Bool
    var resizable: Bool
    var controlBox: Bool
    var topMost: Bool
    var opacity: Double
    var modal: Bool
    var nodes: [ControlNode]
}

struct ControlNode: Codable, Identifiable {
    var id: Int
    var type: String
    var name: String
    var x: Int
    var y: Int
    var w: Int
    var h: Int
    var visible: Bool
    var enabled: Bool
    var text: String
    var back: Int64?
    var fore: Int64?
    var fontSize: Double?
    var bold: Bool?
    var checked: Bool?
    var threeState: Bool?
    var selectedIndex: Int?
    var items: [String]?
    var checkedItems: [Bool]?
    var min: Int?
    var max: Int?
    var value: Int?
    var multiline: Bool?
    var readOnly: Bool?
    var password: Bool?
    var columns: [String]?
    var colWidths: [Int]?
    var rows: [[String]]?
    var checkboxColumns: [Bool]?
    var selectedRow: Int?
    var selectedColumn: Int?
    var selected: [Int]?
    var tree: [TreeNodeData]?
    var link: Bool?
    var tabs: [String]?

    var foregroundColor: Color {
        guard let fore = fore else { return Color.primary }
        return Color(argb: fore)
    }

    var backgroundColor: Color {
        guard let back = back else { return Color.clear }
        return Color(argb: back)
    }
}

struct TreeNodeData: Codable {
    var text: String
    var expanded: Bool?
    var selected: Bool?
    var children: [TreeNodeData]?
}

extension Color {
    init(argb: Int64) {
        let value = UInt32(truncatingIfNeeded: argb)
        let a = Double((value >> 24) & 0xFF) / 255.0
        let r = Double((value >> 16) & 0xFF) / 255.0
        let g = Double((value >> 8) & 0xFF) / 255.0
        let b = Double(value & 0xFF) / 255.0
        self.init(.sRGB, red: r, green: g, blue: b, opacity: a == 0 ? 0 : a)
    }
}

struct ActionMessage: Codable {
    var type: String = "action"
    var form: Int
    var control: Int
    var action: String
    var value: JSONValue?
    var index: Int?
    var row: Int?
    var col: Int?
}

struct ResizeMessage: Codable {
    var type: String = "resizeForm"
    var form: Int
    var x: Int
    var y: Int
    var width: Int
    var height: Int
}

enum JSONValue: Codable {
    case string(String)
    case int(Int)
    case bool(Bool)
    case double(Double)
    case null

    init(from decoder: Decoder) throws {
        let container = try decoder.singleValueContainer()
        if container.decodeNil() {
            self = .null
        } else if let value = try? container.decode(Bool.self) {
            self = .bool(value)
        } else if let value = try? container.decode(Int.self) {
            self = .int(value)
        } else if let value = try? container.decode(Double.self) {
            self = .double(value)
        } else if let value = try? container.decode(String.self) {
            self = .string(value)
        } else {
            self = .null
        }
    }

    func encode(to encoder: Encoder) throws {
        var container = encoder.singleValueContainer()
        switch self {
        case .string(let value): try container.encode(value)
        case .int(let value): try container.encode(value)
        case .bool(let value): try container.encode(value)
        case .double(let value): try container.encode(value)
        case .null: try container.encodeNil()
        }
    }
}

struct ShardConfig: Codable, Identifiable {
    var Description: String
    var ClientPath: String
    var CUOClient: String
    var ClientFolder: String
    var Host: String
    var Port: UInt32
    var PatchEnc: Bool
    var OSIEnc: Bool
    var Selected: Bool

    var id: String { Description }
}

struct AllShardsFile: Codable {
    var AllowBeta: Bool
    var ShowLauncher: Bool
    var Shards: [String: ShardConfig]
}
