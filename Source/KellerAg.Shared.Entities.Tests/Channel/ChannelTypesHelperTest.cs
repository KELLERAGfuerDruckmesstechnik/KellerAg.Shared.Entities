using KellerAg.Shared.Entities.Channel;
using KellerAg.Shared.Entities.Device;
using KellerAg.Shared.Entities.FileFormat;
using KellerAg.Shared.Entities.Units;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json;
using System.Linq;

namespace KellerAg.Shared.Entities.Tests.Channel
{
    [TestClass]
    public class ChannelTypesHelperTest
    {
        [DataTestMethod]
        [DataRow(DeviceType.S30X)]
        [DataRow(DeviceType.S30X2)]
        [DataRow(DeviceType.DCX22AA)]
        public void GetDeviceStandardChannelsStatic_WhenDeviceUsesDcx22AaMap_ThenChannelSlotsArePreserved(DeviceType deviceType)
        {
            var channels = ChannelTypesHelper.GetDeviceStandardChannelsStatic(deviceType, null);

            var expected = new[]
            {
                ChannelType.Pd_P1P2,
                ChannelType.P1,
                ChannelType.P2,
                ChannelType.T,
                ChannelType.TOB1,
                ChannelType.TOB2,
                ChannelType.Undefined,
                ChannelType.Undefined,
                ChannelType.Undefined,
                ChannelType.Undefined
            };

            Assert.IsNotNull(channels);
            CollectionAssert.AreEqual(expected, channels);
        }

        [DataTestMethod]
        [DataRow(ChannelType.P1_Magnitude, 101, "|P1|")]
        [DataRow(ChannelType.Pd_P1P2_Magnitude, 102, "|P1-P2|")]
        public void Series30MagnitudeChannel_HasStablePressureIdentity(ChannelType type, int id, string name)
        {
            var info = ChannelInfo.GetChannelInfo(type);

            Assert.AreEqual(id, (int)type);
            Assert.AreEqual(id, info.MeasurementDefinitionId);
            Assert.AreEqual(type, info.ChannelType);
            Assert.AreEqual(name, info.Name);
            Assert.AreEqual(UnitType.Pressure, ChannelInfo.GetUnitType(id));
            Assert.AreEqual(type, ChannelInfo.GetMeasurementDefinitionType(id));
            Assert.AreEqual(id, ChannelInfo.GetMeasurementDefinitionId(type));
            Assert.IsFalse(ChannelTypesHelper.NotPhysicalChannels.Contains(type));

            var restored = JsonConvert.DeserializeObject<ChannelInfo>(JsonConvert.SerializeObject(info));
            Assert.AreEqual(type, restored.ChannelType);
            Assert.AreEqual(id, restored.MeasurementDefinitionId);
            Assert.AreEqual(name, restored.Name);
            Assert.AreEqual(UnitType.Pressure, restored.UnitType);
        }

        [TestMethod]
        public void Series30MagnitudeChannels_HaveUniqueIdsAndRoundTripInMeasurementHeader()
        {
            var types = ChannelInfo.GetChannels();
            Assert.AreEqual(types.Length, types.Select(x => x.MeasurementDefinitionId).Distinct().Count());
            Assert.AreEqual(100, (int)ChannelType.Calculation);
            Assert.AreEqual(1, (int)ChannelType.Pd_P1P2);

            var header = new MeasurementFileFormatHeader
            {
                MeasurementDefinitionsInBody = new[] { (int)ChannelType.P1_Magnitude, (int)ChannelType.Pd_P1P2_Magnitude }
            };
            var json = JsonConvert.SerializeObject(header);
            var restored = JsonConvert.DeserializeObject<MeasurementFileFormatHeader>(json);

            CollectionAssert.AreEqual(new[] { 101, 102 }, restored.MeasurementDefinitionsInBody);
            CollectionAssert.AreEqual(new[] { ChannelType.P1_Magnitude, ChannelType.Pd_P1P2_Magnitude },
                restored.MeasurementDefinitionsInBody.Select(ChannelInfo.GetMeasurementDefinitionType).ToArray());
        }
    }
}
