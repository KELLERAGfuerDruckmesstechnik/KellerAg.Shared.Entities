using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace KellerAg.Shared.Entities.Communication.DemoDevices
{
    /// <summary>
    /// Simulates a Modbus device by replaying register values and measurement records that were previously
    /// captured into a demo file (see KellerAg.Shared.DeviceCommunication.ReadMemory.ReadMemory.ReadWholeModbusMemory
    /// and ReadWholeModbusMemoryAndRecords).
    /// Supports Modbus Function 3 (Read Holding Registers) and Function 6 (Write Single Register) requests, which is
    /// what KellerAg.Shared.DeviceCommunication.Protocol.ModBusProtocol/ModbusProtocolExtension use for reading/writing
    /// registers, as well as the Kellerbus-style "self contained packet" requests (KellerProtocol.F120) that
    /// KellerAg.Shared.DeviceCommunication.ReadMeasurement.NewRecordStructure.NewRecordReadMeasurement uses to read
    /// stored measurement record headers/data.
    /// </summary>
    public class ModbusDemoDevice : ICommunication
    {
        public ModbusDemoDevice(string deviceName, string file)
        {
            Name = deviceName;
            Configuration = new ModbusDemoDeviceConfiguration(file);
            RecordConfiguration = new ModbusDemoRecordConfiguration(file);
        }

        /// <summary>Register address of MDB_RCRD_INTERNAL_CMD, used to select the block/command for record reading.</summary>
        private const int RecordInternalCmdRegisterAddress = 0xB03C;

        /// <summary>Register address of MDB_CLASS_GROUP: low byte = class, high byte = group.</summary>
        private const int ClassGroupRegisterAddress = 0x020E;

        /// <summary>Register address of MDB_CFG_YEAR_WEEK: low byte = year, high byte = week (used as firmware major/minor).</summary>
        private const int YearWeekRegisterAddress = 0x020F;

        public string Name { get; }

        public bool EchoOn { get; set; }
        public bool AutoEcho { get; set; }
        public bool IsOpen => true;
        public bool IsBluetoothClassic { get; set; }
        public bool IsBluetoothLowEnergy { get; set; }

        public int Speed => 9600;
        public object Interface { get; set; }
        public event EventHandler<NewBytesArgument> ReadContinuousOnByte;

        internal ModbusDemoDeviceConfiguration Configuration;
        internal ModbusDemoRecordConfiguration RecordConfiguration;

        private byte _currentRecordBlockId;

        public byte[] SendSelfContainedPacket(byte[] dataSend, int numberOfBytesIndex,
            int numberOfBytesLength = 2)
        {
            // Request layout (KellerProtocol.F120): [address, functionCode=120, registerSelector, location(3 bytes), numberOfElements(2 bytes), CRC(2 bytes)]
            if (dataSend.Length < 8)
            {
                throw new NotImplementedException();
            }

            var address = dataSend[0];
            var functionCode = dataSend[1];
            var registerSelector = dataSend[2];
            var location = (dataSend[3] << 16) + (dataSend[4] << 8) + dataSend[5];

            byte[] data;
            switch (registerSelector)
            {
                case 0x02: // Read record header
                    data = RecordConfiguration.GetHeader(_currentRecordBlockId) ?? Array.Empty<byte>();
                    break;
                case 0x03: // Read record data
                    data = location == 0 ? RecordConfiguration.GetData(_currentRecordBlockId) ?? Array.Empty<byte>() : Array.Empty<byte>();
                    break;
                default:
                    data = Array.Empty<byte>();
                    break;
            }

            var numberOfBytes = data.Length;
            // Response layout: [registerSelector, location(3 bytes), numberOfBytes(2 bytes), data]
            var payload = new byte[] { registerSelector, dataSend[3], dataSend[4], dataSend[5], (byte)(numberOfBytes >> 8), (byte)(numberOfBytes & 0xFF) }
                .Concat(data)
                .ToArray();

            var response = new byte[] { address, functionCode }.Concat(payload).ToArray();
            return AppendKellerbusCrc(response);
        }

        public void send(byte[] command, out byte[] rcfBuffer, int readByteCount)
        {
            rcfBuffer = Array.Empty<byte>();
            if (command.Length < 4)
            {
                return;
            }

            var address = command[0];
            var functionCode = command[1];

            switch (functionCode)
            {
                case 3: // Read Holding Registers
                    {
                        if (command.Length < 6)
                        {
                            return;
                        }

                        var registerAddress = (command[2] << 8) + command[3];
                        var registerCount = (command[4] << 8) + command[5];
                        var expectedByteCount = registerCount * 2;

                        var data = Configuration.Get(registerAddress) ?? new byte[expectedByteCount];
                        if (data.Length < expectedByteCount)
                        {
                            data = data.Concat(new byte[expectedByteCount - data.Length]).ToArray();
                        }
                        else if (data.Length > expectedByteCount)
                        {
                            data = data.Take(expectedByteCount).ToArray();
                        }

                        var response = new byte[] { address, functionCode, (byte)data.Length }
                            .Concat(data)
                            .ToArray();
                        rcfBuffer = AppendModbusCrc(response);
                        break;
                    }
                case 6: // Write Single Register
                    {
                        if (command.Length < 6)
                        {
                            return;
                        }

                        var registerAddress = (command[2] << 8) + command[3];
                        if (registerAddress == RecordInternalCmdRegisterAddress)
                        {
                            // MDB_RCRD_INTERNAL_CMD: byte 0 = command (1=Read Headers, 2=Read Data, 3=Stop, 4=Erase), byte 1 = block id
                            _currentRecordBlockId = command[5];
                        }

                        // Modbus Function 6 response is an echo of the request.
                        rcfBuffer = AppendModbusCrc(command.Take(6).ToArray());
                        break;
                    }
                case 48: // Kellerbus-style KellerProtocol.F48 "initialize and unlock" request, must work for every device.
                    {
                        // Response layout (KellerProtocol.F48): [class, group, year, week, reserved, reserved] (6 data bytes)
                        var classGroup = Configuration.Get(ClassGroupRegisterAddress) ?? new byte[] { 0, 0 };
                        var yearWeek = Configuration.Get(YearWeekRegisterAddress) ?? new byte[] { 0, 0 };

                        var deviceClass = classGroup.Length > 0 ? classGroup[0] : (byte)0;
                        var deviceGroup = classGroup.Length > 1 ? classGroup[1] : (byte)0;
                        var year = yearWeek.Length > 0 ? yearWeek[0] : (byte)0;
                        var week = yearWeek.Length > 1 ? yearWeek[1] : (byte)0;

                        var response = new byte[] { address, functionCode, deviceClass, deviceGroup, year, week, 0, 0 };
                        rcfBuffer = AppendKellerbusCrc(response);
                        break;
                    }
                default:
                    throw new NotImplementedException($"Modbus function code {functionCode} is not supported by the demo device.");
            }
        }


        public void ReadContinuous(CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public byte[] Send(byte[] dataSend, int readByteCount)
        {
            throw new NotImplementedException();
        }

        public byte[] Send(byte[] dataSend, byte endSign)
        {
            throw new NotImplementedException();
        }

        public void send(byte[] command, out byte[] rcfBuffer, byte endSign)
        {
            throw new NotImplementedException();
        }

        public void open(object sender)
        {
        }

        public void close(object sender)
        {
        }

        public void setConfig(Dictionary<string, object> newConfig)
        {
            throw new NotImplementedException();
        }

        public bool setConfig(string key, object value)
        {
            throw new NotImplementedException();
        }

        public object getConfig(string key)
        {
            throw new NotImplementedException();
        }

        public Dictionary<string, object> getConfigCopy()
        {
            throw new NotImplementedException();
        }

        private static byte[] AppendModbusCrc(byte[] buffer)
        {
            var crc = Crc16(buffer, 0, buffer.Length);
            // Modbus transmits CRC low byte first, high byte second.
            return buffer.Concat(new[] { crc[1], crc[0] }).ToArray();
        }

        private static byte[] AppendKellerbusCrc(byte[] buffer)
        {
            var crc = Crc16(buffer, 0, buffer.Length);
            // Kellerbus (KellerProtocol.F120 / SendSelfContainedPacket) transmits CRC high byte first, low byte second.
            return buffer.Concat(crc).ToArray();
        }

        private static byte[] Crc16(byte[] buffer, int offset, int byteCount)
        {
            const ushort polynomial = 0xA001;

            ushort crc = 0xFFFF;

            for (var i = 0; i < byteCount; i++)
            {
                crc = (ushort)(crc ^ buffer[offset + i]);

                for (var n = 0; n < 8; n++)
                {
                    var ex = crc % 2 == 1;
                    crc = (ushort)(crc / 2);
                    if (ex)
                        crc = (ushort)(crc ^ polynomial);
                }
            }

            return new[] { (byte)(crc >> 8), (byte)(crc & 0x00ff) };
        }
    }
}
