using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace KellerAg.Shared.Entities.Communication.DemoDevices
{
    /// <summary>
    /// Parses a demo file created by KellerAg.Shared.DeviceCommunication.ReadMemory.ReadMemory.ReadWholeModbusMemory
    /// into a lookup by register address. The file contains one line per register in the format
    /// "RegisterAddress | RegisterName | byte byte byte...". Lines starting with "//" are treated as comments and ignored.
    /// </summary>
    internal class ModbusDemoDeviceConfiguration
    {
        internal ModbusDemoDeviceConfiguration(string file)
        {
            _registers = new Dictionary<int, byte[]>();
            InitializeFile(file);
        }

        private readonly Dictionary<int, byte[]> _registers;

        public bool TryGet(int registerAddress, out byte[] data)
        {
            return _registers.TryGetValue(registerAddress, out data);
        }

        public byte[] Get(int registerAddress)
        {
            return _registers.TryGetValue(registerAddress, out var data) ? data : null;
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

                if (!int.TryParse(parts[0].Trim(), out var registerAddress))
                {
                    continue;
                }

                var valuesString = parts[2].Trim();
                var values = string.IsNullOrEmpty(valuesString)
                    ? Array.Empty<byte>()
                    : valuesString.Split(' ').Select(byte.Parse).ToArray();

                _registers[registerAddress] = values;
            }
        }
    }
}
