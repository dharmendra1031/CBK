using System.Globalization;
using System.Resources;
using CBK.Web;
using Xunit;

namespace CBK.Tests;

public class LocalizationTests
{
    [Theory]
    [InlineData("en", "Dashboard", "Dashboard")]
    [InlineData("ar", "Dashboard", "لوحة التحكم")]
    [InlineData("ar", "Stock transfer", "تحويل المخزون")]
    public void SharedResourcesContainTranslations(string culture, string key, string expected)
    {
        var resources = new ResourceManager("CBK.Web.Resources.SharedResource", typeof(SharedResource).Assembly);
        Assert.Equal(expected, resources.GetString(key, CultureInfo.GetCultureInfo(culture)));
    }
}
