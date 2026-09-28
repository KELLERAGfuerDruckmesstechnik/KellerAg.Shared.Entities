using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KellerAg.Shared.Entities.Communication.DemoDevices
{
    /// <summary>
    /// Parses the RECORD_HEADER and RECORD_DATA lines of a demo file created by
    /// KellerAg.Shared.DeviceCommunication.ReadMemory.ReadMemory.ReadWholeModbusMemoryAndRecords
    /// into lookups by block id, so ModbusDemoDevice can replay stored measurement records.
    /// </summary>
    internal class ModbusDemoRecordConfiguration
    {
        internal ModbusDemoRecordConfiguration(string file)
        {
            _headers = new Dictionary<int, byte[]>();
            _data = new Dictionary<int, byte[]>();
            InitializeFile(file);
        }

        private readonly Dictionary<int, byte[]> _headers;
        private readonly Dictionary<int, byte[]> _data;

        public IReadOnlyCollection<byte[]> Headers => _headers.Values;

        public byte[] GetHeader(int blockId)
        {
            return _headers.TryGetValue(blockId, out var header) ? header : null;
        }

        public byte[] GetData(int blockId)
        {
            return _data.TryGetValue(blockId, out var data) ? data : null;
        }

        private void InitializeFile(string file)
        {
            var fileContent = File.ReadAllLines(file);
            foreach (var content in fileContent)
            {
                if (string.IsNullOrWhiteSpace(content) || content.StartsWith("//"))
                {
                    continue;
                }

                var parts = content.Split('|');
                if (parts.Length < 3)
                {
                    continue;
                }

                var lineType = parts[0].Trim();
                if (lineType != "RECORD_HEADER" && lineType != "RECORD_DATA")
                {
                    continue;
                }

                if (!int.TryParse(parts[1].Trim(), out var blockId))
                {
                    continue;
                }

                var valuesString = parts[2].Trim();
                var values = string.IsNullOrEmpty(valuesString)
                    ? Array.Empty<byte>()
                    : valuesString.Split(' ').Select(byte.Parse).ToArray();

                if (lineType == "RECORD_HEADER")
                {
                    _headers[blockId] = values;
                }
                else
                {
                    _data[blockId] = values;
                }
            }
        }
    }
}
