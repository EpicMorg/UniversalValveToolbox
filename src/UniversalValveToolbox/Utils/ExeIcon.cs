#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Media.Imaging;

namespace UniversalValveToolbox.Utils {
    /// <summary>
    /// Reads the main icon of a Windows executable straight from its PE resources (RT_GROUP_ICON / RT_ICON),
    /// without System.Drawing or shell APIs: plain file reading, works with NativeAOT.
    /// Replaces Icon.ExtractAssociatedIcon of the WinForms version.
    /// </summary>
    internal static class ExeIcon {
        private const int RtIcon = 3;
        private const int RtGroupIcon = 14;

        /// <summary>The icon image closest to <paramref name="size"/> px (the smallest one at least that big), or null.</summary>
        public static Bitmap? Load(string path, int size) {
            try {
                using var stream = File.OpenRead(path);
                var pe = new PeResources(stream);
                if (pe.FindFirst(RtGroupIcon) is not { } group)
                    return null;

                var entry = PickEntry(group, size);
                if (entry is null || pe.FindById(RtIcon, entry.Value.Id) is not { } image)
                    return null;

                // PNG-compressed entries (256 px icons) are PNG files; the others are DIBs: wrap them in a one-image .ico
                var data = IsPng(image) ? image : WrapAsIco(image, entry.Value);
                return new Bitmap(new MemoryStream(data));
            } catch (Exception) {
                return null; // not a PE file, no icon, unexpected layout: the list just shows no icon
            }
        }

        private readonly record struct GroupEntry(byte Width, byte Height, byte Colors, ushort Planes, ushort BitCount, ushort Id) {
            public int Size => Width == 0 ? 256 : Width;
        }

        private static GroupEntry? PickEntry(byte[] group, int size) {
            // GRPICONDIR: reserved(2) type(2) count(2), then GRPICONDIRENTRY (14 bytes) per image
            var count = BitConverter.ToUInt16(group, 4);
            var entries = new List<GroupEntry>();
            for (var i = 0; i < count; i++) {
                var o = 6 + i * 14;
                if (o + 14 > group.Length)
                    break;
                entries.Add(new GroupEntry(group[o], group[o + 1], group[o + 2],
                    BitConverter.ToUInt16(group, o + 4), BitConverter.ToUInt16(group, o + 6), BitConverter.ToUInt16(group, o + 12)));
            }
            if (entries.Count == 0)
                return null;

            // smallest image >= size (best color depth among equal sizes); otherwise the largest one
            entries.Sort((a, b) => a.Size != b.Size ? a.Size.CompareTo(b.Size) : b.BitCount.CompareTo(a.BitCount));
            foreach (var e in entries) {
                if (e.Size >= size)
                    return e;
            }
            return entries[^1];
        }

        private static bool IsPng(byte[] data) =>
            data.Length > 8 && data[0] == 0x89 && data[1] == (byte)'P' && data[2] == (byte)'N' && data[3] == (byte)'G';

        private static byte[] WrapAsIco(byte[] dib, GroupEntry entry) {
            using var ms = new MemoryStream();
            using var w = new BinaryWriter(ms);
            w.Write((ushort)0); w.Write((ushort)1); w.Write((ushort)1);           // ICONDIR: one icon
            w.Write(entry.Width); w.Write(entry.Height); w.Write(entry.Colors); w.Write((byte)0);
            w.Write(entry.Planes); w.Write(entry.BitCount);
            w.Write((uint)dib.Length); w.Write((uint)22);                          // image right after the 22-byte header
            w.Write(dib);
            return ms.ToArray();
        }

        /// <summary>Minimal PE resource directory reader (types -> names/ids -> languages -> data).</summary>
        private sealed class PeResources {
            private readonly Stream stream;
            private readonly BinaryReader reader;
            private readonly List<(uint Va, uint Size, uint RawPtr)> sections = new();
            private readonly long rsrcBase;

            public PeResources(Stream stream) {
                this.stream = stream;
                reader = new BinaryReader(stream);

                stream.Position = 0x3C;
                var peOffset = reader.ReadInt32();
                stream.Position = peOffset;
                if (reader.ReadUInt32() != 0x00004550) // "PE\0\0"
                    throw new InvalidDataException("not a PE file");

                stream.Position += 2;                                  // Machine
                var sectionCount = reader.ReadUInt16();
                stream.Position += 12;                                 // TimeDateStamp, symbol table, symbol count
                var optionalSize = reader.ReadUInt16();
                stream.Position += 2;                                  // Characteristics

                var optional = stream.Position;
                var pe32Plus = reader.ReadUInt16() == 0x20B;
                // data directory #2 (resources): after 96 (PE32) / 112 (PE32+) bytes of the optional header
                stream.Position = optional + (pe32Plus ? 112 : 96) + 2 * 8;
                var rsrcRva = reader.ReadUInt32();
                if (rsrcRva == 0)
                    throw new InvalidDataException("no resources");

                stream.Position = optional + optionalSize;
                for (var i = 0; i < sectionCount; i++) {
                    stream.Position += 8;                              // Name
                    var virtualSize = reader.ReadUInt32();
                    var va = reader.ReadUInt32();
                    var rawSize = reader.ReadUInt32();
                    var rawPtr = reader.ReadUInt32();
                    stream.Position += 16;
                    sections.Add((va, Math.Max(virtualSize, rawSize), rawPtr));
                }
                rsrcBase = ToOffset(rsrcRva);
            }

            public byte[]? FindFirst(int type) => Find(type, id: null);

            public byte[]? FindById(int type, int id) => Find(type, id);

            private byte[]? Find(int type, int? id) {
                var typeDir = Entry(rsrcBase, e => e.Id == type);
                var nameDir = typeDir is null ? null : Entry(typeDir.Value, e => id is null || e.Id == id);
                var langData = nameDir is null ? null : Entry(nameDir.Value, _ => true);
                if (langData is null)
                    return null;

                // IMAGE_RESOURCE_DATA_ENTRY: data RVA, size
                stream.Position = langData.Value;
                var dataRva = reader.ReadUInt32();
                var size = reader.ReadUInt32();
                stream.Position = ToOffset(dataRva);
                return reader.ReadBytes((int)size);
            }

            /// <summary>First entry of the directory at <paramref name="dir"/> matching <paramref name="match"/>; returns where it points.</summary>
            private long? Entry(long dir, Func<(uint Id, bool Named), bool> match) {
                stream.Position = dir + 12;
                var named = reader.ReadUInt16();
                var ids = reader.ReadUInt16();
                for (var i = 0; i < named + ids; i++) {
                    stream.Position = dir + 16 + i * 8;
                    var name = reader.ReadUInt32();
                    var target = reader.ReadUInt32();
                    var isNamed = (name & 0x80000000) != 0;
                    if (match((isNamed ? uint.MaxValue : name, isNamed)))
                        return rsrcBase + (target & 0x7FFFFFFF);
                }
                return null;
            }

            private long ToOffset(uint rva) {
                foreach (var (va, size, rawPtr) in sections) {
                    if (rva >= va && rva < va + size)
                        return rva - va + rawPtr;
                }
                throw new InvalidDataException("RVA outside sections");
            }
        }
    }
}
