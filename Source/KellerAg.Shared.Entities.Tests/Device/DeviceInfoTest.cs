using KellerAg.Shared.Entities.Device;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Shouldly;

namespace KellerAg.Shared.Entities.Tests.Device
{
    [TestClass]
    public class DeviceInfoTest
    {
        [TestInitialize]
        public void Initialize()
        {
        }
        [TestMethod]
        public void GetInfo_WhenClassAndGroupHaveAre10And2_ThenLeoRecordIsReturned()
        {
            var info = DeviceInfo.GetInfo("10.2");

            info.Class.ShouldBe(10);
            info.Group.ShouldBe(2);
        }

        [TestMethod]
        public void GetInfo_WhenClassAndGroupIsNull_ThenTheDefaultIsReturned()
        {
            var info = DeviceInfo.GetInfo(null);

            info.Class.ShouldBe(0);
            info.Group.ShouldBe(0);
        }

        [TestMethod]
        public void GetInfo_WhenClassAndGroupIsCorrupted_ThenTheDefaultIsReturned()
        {
            var info = DeviceInfo.GetInfo("10.");

            info.Class.ShouldBe(0);
            info.Group.ShouldBe(0);
        }

        [DataTestMethod]
        [DataRow(100, 30)]
        [DataRow(100, 40)]
        [DataRow(100, 99)]
        [DataRow(100, 0)]
        public void GetInfo_WhenClassIs100_ThenBootloaderWithReportedGroupIsReturned(int deviceClass, int group)
        {
            var info = DeviceInfo.GetInfo(deviceClass, group);

            info.DeviceType.ShouldBe(DeviceType.Bootloader);
            info.IsBootloader.ShouldBeTrue();
            info.Class.ShouldBe(100);
            info.Group.ShouldBe(group);
            info.Name.ShouldBe("Bootloader");
        }

        [TestMethod]
        public void GetInfo_WhenClassAndGroupStringIs100_30_ThenOtaBootloaderIsReturned()
        {
            var info = DeviceInfo.GetInfo("100.30");

            info.DeviceType.ShouldBe(DeviceType.Bootloader);
            info.Group.ShouldBe(30);
            info.Description.ShouldBe("OTA bootloader");
        }

        [DataTestMethod]
        [DataRow(0, 0, DeviceType.Unknown)]
        [DataRow(99, 1, DeviceType.Unknown)]
        [DataRow(101, 30, DeviceType.Unknown)]
        [DataRow(31, 1, DeviceType.LEO_Ultimate)]
        public void GetInfo_WhenClassIsNot100_ThenItIsNotClassifiedAsBootloader(int deviceClass, int group, DeviceType expected)
        {
            var info = DeviceInfo.GetInfo(deviceClass, group);

            info.DeviceType.ShouldBe(expected);
            info.IsBootloader.ShouldBeFalse();
        }

        [TestMethod]
        public void DeviceTypes_Bootloader_IsNotConverterLoggerOrIotAndHasLookups()
        {
            DeviceTypes.IsBootloader(DeviceType.Bootloader).ShouldBeTrue();
            DeviceTypes.IsConverter(DeviceType.Bootloader).ShouldBeFalse();
            DeviceTypes.IsLoggerDevice(DeviceType.Bootloader).ShouldBeFalse();
            DeviceTypes.IsIotDevice(DeviceType.Bootloader).ShouldBeFalse();
            DeviceTypes.IsLeoUltimateDevice(DeviceType.Bootloader).ShouldBeFalse();
            DeviceTypes.PictureFileName.ShouldContainKey(DeviceType.Bootloader);
            DeviceTypes.ProductUrl().ShouldContainKey(DeviceType.Bootloader);
        }
    }
}