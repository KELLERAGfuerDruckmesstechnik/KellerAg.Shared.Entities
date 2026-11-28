using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Serialization;
using KellerAg.Shared.Entities.Calculations;
using KellerAg.Shared.Entities.Channel;
using KellerAg.Shared.Entities.EventTrigger;

namespace KellerAg.Shared.Entities.DeviceConfiguration
{
    /// <summary>
    /// Preset of a classic KELLER logger (LEO5, LEO Record, DCX family); <see cref="DeviceConfigurationModel.DeviceConfigurationType"/> 4.
    /// A section that is <c>null</c> is not part of the preset and is filled from the factory settings before writing.
    /// Calibration (gain, offset of the sensor) is deliberately not part of a preset.
    /// </summary>
    public class LoggerDeviceConfigurationModel : DeviceConfigurationModel
    {
        public const int ConfigurationType = 4;
        public const int CurrentVersion = 1;

        public override int DeviceConfigurationVersion { get; set; } = CurrentVersion;

        public override int DeviceConfigurationType { get; set; } = ConfigurationType;

        public LoggerRecordingSettings Recording { get; set; }

        public LoggerEventSettings Event { get; set; }

        public LoggerWaterSettings Water { get; set; }

        /// <summary>Only LEO5 / LEO Record.</summary>
        public LoggerUnitsSettings Units { get; set; }

        /// <summary>Only LEO5 / LEO Record.</summary>
        public LoggerManoFunctionsSettings ManoFunctions { get; set; }

        /// <summary>Only DCX-CTD.</summary>
        public LoggerConductivitySettings Conductivity { get; set; }

        /// <summary>Deep copy.</summary>
        public LoggerDeviceConfigurationModel Clone() => new LoggerDeviceConfigurationModel
        {
            DeviceConfigurationVersion = DeviceConfigurationVersion,
            DeviceConfigurationType = DeviceConfigurationType,
            DeviceClass = DeviceClass,
            DeviceGroup = DeviceGroup,
            Recording = Recording?.Clone(),
            Event = Event?.Clone(),
            Water = Water?.Clone(),
            Units = Units?.Clone(),
            ManoFunctions = ManoFunctions?.Clone(),
            Conductivity = Conductivity?.Clone()
        };
    }

    public class LoggerRecordingSettings
    {
        /// <summary>1 = circular memory, 0 = linear memory (stops when memory full).</summary>
        public int MemoryMode { get; set; }

        /// <summary>Channels that are recorded. Channels the device does not offer are ignored when writing.</summary>
        public List<ChannelType> RecordChannels { get; set; } = new List<ChannelType>();

        public bool PrimaryIntervalActive { get; set; }

        public TimeSpan PrimaryInterval { get; set; }

        /// <summary>Secondary (averaging) interval. Cannot be active together with an event.</summary>
        public bool SecondaryIntervalActive { get; set; }

        public TimeSpan SecondaryInterval { get; set; }

        public int SecondaryIntervalMeasurementsForAverage { get; set; }

        public LoggerRecordingSettings Clone()
        {
            var copy = (LoggerRecordingSettings)MemberwiseClone();
            copy.RecordChannels = RecordChannels?.ToList();
            return copy;
        }
    }

    public class LoggerEventSettings
    {
        /// <summary><see cref="RecordingEvent.None"/> disables event recording.</summary>
        public RecordingEvent EventType { get; set; } = RecordingEvent.None;

        public TimeSpan DetectionInterval { get; set; }

        public TimeSpan MeasureInterval { get; set; }

        public double PrimaryValue { get; set; }

        public double SecondaryValue { get; set; }

        public ChannelType TriggerChannel { get; set; } = ChannelType.Undefined;

        public int MeasurementsForAverage { get; set; }

        /// <summary>A real event (not "none" and not the secondary interval).</summary>
        [IgnoreDataMember]
        public bool IsActive => EventType != RecordingEvent.None && EventType != RecordingEvent.Interval;

        public LoggerEventSettings Clone() => (LoggerEventSettings)MemberwiseClone();
    }

    public class LoggerWaterSettings
    {
        public bool IsActive { get; set; }

        public DeviceCalculationType CalculationType { get; set; }

        public ChannelType HydrostaticChannel { get; set; } = ChannelType.P1;

        /// <summary><see cref="ChannelType.Undefined"/> = no barometric compensation.</summary>
        public ChannelType BarometricChannel { get; set; } = ChannelType.Undefined;

        public double InstallationLength { get; set; }

        public double HeightOfWellheadAboveSeaLevel { get; set; }

        /// <summary>Offset of the water level calculation (not the sensor calibration offset).</summary>
        public double Offset { get; set; }

        public double Density { get; set; }

        public double Gravity { get; set; }

        public double FormFactor { get; set; }

        public double FormWidth { get; set; }

        public double FormAngle { get; set; }

        public double WallHeight { get; set; }

        public LoggerWaterSettings Clone() => (LoggerWaterSettings)MemberwiseClone();
    }

    public class LoggerUnitsSettings
    {
        public byte StartupUnit { get; set; }

        /// <summary>Raw bit field (2 bytes) of the enabled units, as read from the device.</summary>
        public byte[] EnabledUnits { get; set; } = new byte[2];

        public List<LoggerUserUnit> UserUnits { get; set; } = new List<LoggerUserUnit>();

        public LoggerUnitsSettings Clone() => new LoggerUnitsSettings
        {
            StartupUnit = StartupUnit,
            EnabledUnits = (byte[])EnabledUnits?.Clone(),
            UserUnits = UserUnits?.Select(x => x?.Clone()).ToList()
        };
    }

    public class LoggerUserUnit
    {
        /// <summary>Max. 4 ASCII symbols.</summary>
        public string Name { get; set; }

        public double Factor { get; set; }

        public bool IsEnabled { get; set; }

        public LoggerUserUnit Clone() => (LoggerUserUnit)MemberwiseClone();
    }

    public class LoggerManoFunctionsSettings
    {
        /// <summary>Power down time in minutes (5..254).</summary>
        public int PowerDownMinutes { get; set; }

        /// <summary>Raw bit field (2 bytes) of the display functions; a set bit enables the function.</summary>
        public byte[] LockedFunctions { get; set; } = new byte[2];

        /// <summary>Only written to devices with leak mode.</summary>
        public TimeSpan LeakStopTime { get; set; }

        public LoggerManoFunctionsSettings Clone()
        {
            var copy = (LoggerManoFunctionsSettings)MemberwiseClone();
            copy.LockedFunctions = (byte[])LockedFunctions?.Clone();
            return copy;
        }
    }

    public class LoggerConductivitySettings
    {
        /// <summary>Measuring range 1..4 (upper limits 0.2 / 2 / 20 / 200 mS/cm).</summary>
        public int MeasuringRange { get; set; }

        public LoggerConductivitySettings Clone() => (LoggerConductivitySettings)MemberwiseClone();
    }
}
