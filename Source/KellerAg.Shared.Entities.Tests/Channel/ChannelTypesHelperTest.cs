using KellerAg.Shared.Entities.Channel;
using KellerAg.Shared.Entities.Device;
using Microsoft.VisualStudio.TestTools.UnitTesting;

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
    }
}
