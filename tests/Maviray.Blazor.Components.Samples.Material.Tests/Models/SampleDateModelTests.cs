using System.ComponentModel.DataAnnotations;
using Maviray.Blazor.Components.Samples.Material.Client.Models;

namespace Maviray.Blazor.Components.Samples.Material.Tests.Models;

public class SampleDateModelTests
{
    // The limits the page gives the calendar.
    public static TheoryData<int, int, bool> BirthDates => new()
    {
        { -18, 0, true },
        { -18, 1, false },
        { -100, 0, true },
        { -100, -1, false }
    };

    [Theory]
    [MemberData(nameof(BirthDates))]
    public void BirthDate_IsValidForTheDatesTheCalendarOffers(int years, int days, bool valid)
    {
        var model = new SampleDateModel { DateThirteen = DateTime.Today.AddYears(years).AddDays(days) };
        var context = new ValidationContext(model) { MemberName = nameof(SampleDateModel.DateThirteen) };

        Validator.TryValidateProperty(model.DateThirteen, context, null).Should().Be(valid);
    }
}
