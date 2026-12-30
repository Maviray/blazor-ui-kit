using System.Globalization;
using Maviray.Blazor.Components.Core.Enums;
using Maviray.Blazor.Components.Material.Tests.TestUtilities;

namespace Maviray.Blazor.Components.Material.Tests.Components.Inputs;

/// <summary>
///     <see cref="MaviInputDate{TValue}" /> binds <c>DateTime</c> and <c>DateTime?</c>, parses and shows dates in
///     one culture, and keeps text it could not parse on screen with its error.
/// </summary>
public class MaviInputDateTests : ComponentTestBase
{
    private static readonly CultureInfo BritishEnglish = new("en-GB");

    public MaviInputDateTests()
    {
        // The input imports the date picker's JavaScript module after the first render.
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    [Fact]
    public void InputDate_BindsDateTimeAndNullable()
    {
        var date = new DateTime(2026, 3, 9);
        DateTime? nullableDate = null;
        var dateField = Render<MaviInputDate<DateTime>>(p => p
            .Bind(x => x.Value, date, v => date = v)
            .Add(x => x.FormatCulture, BritishEnglish));
        var nullableField = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, nullableDate, v => nullableDate = v)
            .Add(x => x.FormatCulture, BritishEnglish));

        dateField.Find("input").Change("11/12/2026");
        nullableField.Find("input").Change("11/12/2026");

        date.Should().Be(new DateTime(2026, 12, 11));
        nullableDate.Should().Be(new DateTime(2026, 12, 11));

        nullableField.Find("input").Change(string.Empty);

        nullableDate.Should().BeNull();
    }

    [Fact]
    public void InputDate_UnsupportedType_Throws()
    {
        var rendering = () => Render<MaviInputDate<string>>(p => p.Bind(x => x.Value, "2026-03-09", _ => { }));

        rendering.Should().Throw<InvalidOperationException>()
            .WithMessage("*MaviInputDate does not support System.String*");
    }

    [Fact]
    public void TypedDateField_ShowsFormatHint()
    {
        using var _ = new CultureScope("de-DE", "en-US");
        var value = new DateTime(2026, 3, 9);

        var cut = Render<MaviInputDate<DateTime>>(p => p.Bind(x => x.Value, value, v => value = v));

        cut.Find("[id$='-helper']").TextContent.Trim().Should().Be("Format: dd.MM.yyyy");
        cut.Find("input").GetAttribute("aria-describedby").Should().EndWith("-helper");
    }

    [Fact]
    public void FormatHint_YieldsToHelperText_AndHidesOnLockedFields()
    {
        var value = new DateTime(2026, 3, 9);

        var withHelper = Render<MaviInputDate<DateTime>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.HelperText, "Pick the day"));
        var locked = Render<MaviInputDate<DateTime>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.Readonly, true));

        withHelper.Find("[id$='-helper']").TextContent.Trim().Should().Be("Pick the day");
        locked.FindAll("[id$='-helper']").Should().BeEmpty();
    }

    [Fact]
    public void DateField_ParsesAndDisplaysInOneCulture()
    {
        using var _ = new CultureScope("en-US", "en-US");
        var value = new DateTime(2026, 3, 9);
        var cut = Render<MaviInputDate<DateTime>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.FormatCulture, BritishEnglish));

        cut.Find("input").Change("11/12/2026");

        value.Should().Be(new DateTime(2026, 12, 11));
        cut.Find("input").GetAttribute("value").Should().Be("11/12/2026");
    }

    [Fact]
    public void RejectedText_StaysVisibleWithItsError_UntilAValidCommit()
    {
        var model = new DateModel { Start = new DateTime(2026, 3, 9) };
        var editContext = new EditContext(model);
        var field = FieldIdentifier.Create(() => model.Start);
        var cut = Render<MaviInputDate<DateTime>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, model.Start)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime>(this, v => model.Start = v))
            .Add(x => x.ValueExpression, () => model.Start)
            .Add(x => x.Label, "Start")
            .Add(x => x.FormatCulture, BritishEnglish));

        cut.Find("input").Change("not a date");
        cut.Find("input").Blur();

        model.Start.Should().Be(new DateTime(2026, 3, 9));
        cut.Find("input").GetAttribute("value").Should().Be("not a date");
        editContext.GetValidationMessages(field).Should().ContainSingle().Which.Should().Contain("Start");

        cut.Find("input").Change("01/02/2026");

        cut.Find("input").GetAttribute("value").Should().Be("01/02/2026");
        editContext.GetValidationMessages(field).Should().BeEmpty();
    }

    // The calendar highlights the date the field held, so picking it again is the natural way to drop rejected text;
    // the value doesn't change then, and only the validation-state notification reaches a ValidationMessage.
    [Theory]
    [InlineData("Sunday, 31 January 2027", "31/01/2027")]
    [InlineData("Saturday, 30 January 2027", "30/01/2027")]
    public void RejectedText_ClearedByPickingADate_ClearsTheValidationMessage(string day, string shown)
    {
        var model = new DateModel { Start = new DateTime(2027, 1, 31) };
        var editContext = new EditContext(model);
        var cut = Render<MaviInputDate<DateTime>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, model.Start)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime>(this, v => model.Start = v))
            .Add(x => x.ValueExpression, () => model.Start)
            .Add(x => x.Label, "Start")
            .Add(x => x.FormatCulture, BritishEnglish));
        var message = Render<ValidationMessage<DateTime>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.For, () => model.Start));

        cut.Find("input").Change("31/02/2027");
        cut.Find("input").Blur();
        message.FindAll(".validation-message").Should().ContainSingle();

        cut.Find("button[aria-label='Choose date']").Click();
        cut.Find($"[role=dialog] [role=gridcell] button[aria-label='{day}']").Click();

        cut.Find("input").GetAttribute("value").Should().Be(shown);
        editContext.GetValidationMessages().Should().BeEmpty();
        message.FindAll(".validation-message").Should().BeEmpty();
    }

    [Fact]
    public void RejectedText_GoesWhenValueChangesFromOutside()
    {
        DateTime? value = new DateTime(2026, 3, 9);
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Add(x => x.Value, value)
            .Add(x => x.ValueExpression, () => value)
            .Add(x => x.FormatCulture, BritishEnglish));

        cut.Find("input").Change("garbage");
        cut.Render(p => p.Add(x => x.Value, new DateTime(2027, 1, 2)));

        cut.Find("input").GetAttribute("value").Should().Be("02/01/2027");
    }

    [Fact]
    public void NullableField_ClearButton_EmptiesTheValue_AndNonNullableHasNone()
    {
        DateTime? nullable = new DateTime(2026, 3, 9);
        var plain = new DateTime(2026, 3, 9);
        var nullableField = Render<MaviInputDate<DateTime?>>(p => p.Bind(x => x.Value, nullable, v => nullable = v));
        var plainField = Render<MaviInputDate<DateTime>>(p => p.Bind(x => x.Value, plain, v => plain = v));

        plainField.FindAll("button[aria-label='Clear date']").Should().BeEmpty();
        nullableField.Find("button[aria-label='Clear date']").Click();

        nullable.Should().BeNull();
    }

    // ISO 8601 weeks: the year of a week can differ from the calendar year of its days.
    [Theory]
    [InlineData(2026, 5, 11, "2026-W20")]
    [InlineData(2027, 1, 1, "2026-W53")]
    [InlineData(2024, 12, 30, "2025-W01")]
    public void WeekField_ShowsTheIsoYearAndWeek(int year, int month, int day, string shown)
    {
        DateTime? value = new DateTime(year, month, day);

        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.DateInputType, DateInputType.Week));

        cut.Find("input").GetAttribute("value").Should().Be(shown);
    }

    [Fact]
    public void WeekField_ReadsAWeekAndBindsItsMonday()
    {
        DateTime? value = null;
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.DateInputType, DateInputType.Week));

        cut.Find("[id$='-helper']").TextContent.Trim().Should().Be("Format: yyyy-Www");

        cut.Find("input").Change("2026-W20");

        value.Should().Be(new DateTime(2026, 5, 11));
        cut.Find("input").GetAttribute("value").Should().Be("2026-W20");
    }

    [Theory]
    [InlineData("2026-W54")]
    [InlineData("2025-W53")]
    [InlineData("2026-W00")]
    [InlineData("0000-W01")]
    [InlineData("2027-Www")]
    public void WeekField_RejectsAWeekThatDoesNotExist(string text)
    {
        DateTime? value = new DateTime(2026, 5, 11);
        var model = new DateModel();
        var editContext = new EditContext(model);
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .AddCascadingValue(editContext)
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.DateInputType, DateInputType.Week));

        cut.Find("input").Change(text);

        value.Should().Be(new DateTime(2026, 5, 11));
        editContext.GetValidationMessages().Should().ContainSingle().Which.Should().Contain("valid date");
    }

    [Fact]
    public void ImmediateTyping_WithTheCalendar_KeepsTheTypedTextWhileFocused()
    {
        DateTime? value = null;
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.FormatCulture, new CultureInfo("en-US"))
            .Add(x => x.Immediate, true));

        cut.Find("input").Focus();
        cut.Find("input").Input("1/2/2");

        value.Should().Be(new DateTime(2002, 1, 2), "Immediate binds each text that reads as a date");
        cut.Find("input").GetAttribute("value").Should().Be("1/2/2");

        cut.Find("input").Input("1/2/2026");
        cut.Find("input").Blur();

        value.Should().Be(new DateTime(2026, 1, 2));
        cut.Find("input").GetAttribute("value").Should().Be("1/2/2026");
    }

    [Fact]
    public void ImmediateTyping_ThenACalendarPick_ShowsThePickedDate()
    {
        DateTime? value = null;
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.FormatCulture, new CultureInfo("en-US"))
            .Add(x => x.Immediate, true));

        cut.Find("input").Focus();
        cut.Find("input").Input("1/2/2026");
        cut.Find("button[aria-label='Choose date']").Click();
        cut.Find("[role=dialog] [role=gridcell] button[aria-label='Tuesday, 20 January 2026']").Click();

        value.Should().Be(new DateTime(2026, 1, 20));
        cut.Find("input").GetAttribute("value").Should().Be("1/20/2026");
    }

    [Theory]
    [InlineData("09/03/2026", "must be on or after 10/03/2026")]
    [InlineData("21/03/2026", "must be on or before 20/03/2026")]
    public void TypedDate_OutsideMinAndMax_IsRejectedAndKeepsTheValue(string text, string message)
    {
        var (value, editContext, cut) = RenderBounded(new DateTime(2026, 3, 15));

        cut.Find("input").Change(text);
        cut.Find("input").Blur();

        value().Should().Be(new DateTime(2026, 3, 15));
        cut.Find("input").GetAttribute("value").Should().Be(text);
        editContext.GetValidationMessages().Should().ContainSingle().Which.Should().Contain(message);
    }

    // Min and Max are days, as in the calendar: a time of day doesn't push a date out of the range.
    [Theory]
    [InlineData("10/03/2026 00:00", 10, 0)]
    [InlineData("20/03/2026 18:45", 20, 18)]
    public void TypedDateTime_OnTheMinOrMaxDay_IsAccepted(string text, int day, int hour)
    {
        var (value, editContext, cut) = RenderBounded(new DateTime(2026, 3, 15), DateInputType.DateTime);

        cut.Find("input").Change(text);

        value().Should().Be(new DateTime(2026, 3, day, hour, hour == 0 ? 0 : 45, 0));
        editContext.GetValidationMessages().Should().BeEmpty();
    }

    // The range is 10 to 20 March 2026, a Tuesday and a Friday. A month or week counts when part of it is in the range,
    // as "this month" does for a field whose Min is today.
    [Theory]
    [InlineData(DateInputType.Month, "2026-03", 1)]
    [InlineData(DateInputType.Week, "2026-W11", 9)]
    [InlineData(DateInputType.Week, "2026-W12", 16)]
    public void TypedMonthOrWeek_PartlyInTheRange_IsAccepted(DateInputType type, string text, int day)
    {
        var (value, editContext, cut) = RenderBounded(new DateTime(2026, 3, 15), type);

        cut.Find("input").Change(text);

        value().Should().Be(new DateTime(2026, 3, day));
        editContext.GetValidationMessages().Should().BeEmpty();
    }

    [Theory]
    [InlineData(DateInputType.Month, "2026-02")]
    [InlineData(DateInputType.Month, "2026-04")]
    [InlineData(DateInputType.Week, "2026-W10")]
    [InlineData(DateInputType.Week, "2026-W13")]
    public void TypedMonthOrWeek_OutsideTheRange_IsRejected(DateInputType type, string text)
    {
        var (value, editContext, cut) = RenderBounded(new DateTime(2026, 3, 15), type);

        cut.Find("input").Change(text);

        value().Should().Be(new DateTime(2026, 3, 15));
        editContext.GetValidationMessages().Should().ContainSingle();
    }

    // The user didn't type the date, so today's isn't held against a range that doesn't include it.
    [Fact]
    public void TypedTime_InAnEmptyField_IsNotCheckedAgainstTheDateRange()
    {
        var (value, editContext, cut) = RenderBounded(default, DateInputType.Time);

        cut.Find("input").Change("14:30");

        value().TimeOfDay.Should().Be(new TimeSpan(14, 30, 0));
        editContext.GetValidationMessages().Should().BeEmpty();
    }

    [Fact]
    public void ImmediateTyping_OfARejectedDate_KeepsTheValueFromBeforeTheEdit()
    {
        var (value, _, cut) = RenderBounded(new DateTime(2026, 3, 15), immediate: true);

        cut.Find("input").Focus();
        cut.Find("input").Input("12/03/2026");
        value().Should().Be(new DateTime(2026, 3, 12), "Immediate binds each date in the range");

        cut.Find("input").Input("12/04/2026");
        value().Should().Be(new DateTime(2026, 3, 15), "no part of a rejected date stays bound");

        cut.Find("input").Change("12/04/2026");

        value().Should().Be(new DateTime(2026, 3, 15));
    }

    // A field limited to 10 to 20 March 2026.
    private (Func<DateTime> Value, EditContext EditContext, IRenderedComponent<MaviInputDate<DateTime>> Cut) RenderBounded(
        DateTime start, DateInputType type = DateInputType.Date, bool immediate = false)
    {
        var model = new DateModel { Start = start };
        var editContext = new EditContext(model);
        var cut = Render<MaviInputDate<DateTime>>(p => p
            .AddCascadingValue(editContext)
            .Add(x => x.Value, model.Start)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime>(this, v => model.Start = v))
            .Add(x => x.ValueExpression, () => model.Start)
            .Add(x => x.Min, new DateTime(2026, 3, 10, 12, 0, 0))
            .Add(x => x.Max, new DateTime(2026, 3, 20))
            .Add(x => x.DateInputType, type)
            .Add(x => x.Immediate, immediate)
            .Add(x => x.FormatCulture, BritishEnglish));

        return (() => model.Start, editContext, cut);
    }

    [Fact]
    public void RangeAttribute_LimitsTheCalendar()
    {
        var model = new RangedModel { Day = new DateTime(2000, 1, 15) };

        var cut = RenderRanged(model);
        cut.Find("button[aria-label='Choose date']").Click();

        cut.Find("select[aria-label='Year']").QuerySelectorAll("option").Select(o => o.TextContent)
            .Should().Equal("2000", "2001", "2002", "2003", "2004", "2005", "2006", "2007", "2008", "2009", "2010");
        cut.Find("button[aria-label='Friday, 7 January 2000']").HasAttribute("disabled").Should().BeTrue();
        cut.Find("button[aria-label='Monday, 10 January 2000']").HasAttribute("disabled").Should().BeFalse();
    }

    [Fact]
    public void MinAndMaxParameters_WinOverTheRangeAttribute()
    {
        var model = new RangedModel { Day = new DateTime(2020, 6, 15) };

        var cut = RenderRanged(model, p => p
            .Add(x => x.Min, new DateTime(2020, 1, 1))
            .Add(x => x.Max, new DateTime(2021, 12, 31)));
        cut.Find("button[aria-label='Choose date']").Click();

        cut.Find("select[aria-label='Year']").QuerySelectorAll("option").Select(o => o.TextContent)
            .Should().Equal("2020", "2021");
    }

    // The attribute reports a date outside its own range, with the app's message, so the field doesn't reject it.
    [Fact]
    public void TypedDate_OutsideTheRangeAttribute_IsBoundAndLeftToTheModelsValidation()
    {
        var model = new RangedModel();
        var editContext = new EditContext(model);
        editContext.EnableDataAnnotationsValidation(Services);
        var cut = RenderRanged(model, p => p.AddCascadingValue(editContext));

        cut.Find("input").Change("01/06/2020");

        model.Day.Should().Be(new DateTime(2020, 6, 1));
        editContext.GetValidationMessages().Should().Equal("Pick a day of the noughties.");
    }

    private IRenderedComponent<MaviInputDate<DateTime?>> RenderRanged(
        RangedModel model, Action<ComponentParameterCollectionBuilder<MaviInputDate<DateTime?>>>? more = null) =>
        Render<MaviInputDate<DateTime?>>(p =>
        {
            p.Add(x => x.Value, model.Day)
                .Add(x => x.ValueChanged, EventCallback.Factory.Create<DateTime?>(this, v => model.Day = v))
                .Add(x => x.ValueExpression, () => model.Day)
                .Add(x => x.FormatCulture, BritishEnglish);
            more?.Invoke(p);
        });

    [Theory]
    [InlineData(DateInputType.DateTime)]
    [InlineData(DateInputType.Time)]
    public void CalendarPick_KeepsTheTimeOfDayAndKind(DateInputType type)
    {
        var value = new DateTime(2026, 3, 15, 14, 30, 45, DateTimeKind.Utc);
        var cut = Render<MaviInputDate<DateTime>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.DateInputType, type));

        cut.Find("button[aria-label='Choose date']").Click();
        cut.Find("[role=dialog] [role=gridcell] button[aria-label='Friday, 20 March 2026']").Click();

        value.Should().Be(new DateTime(2026, 3, 20, 14, 30, 45));
        value.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void TypedTime_KeepsTheDateAndKind()
    {
        DateTime? value = new DateTime(2026, 3, 15, 14, 30, 0, DateTimeKind.Local);
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.DateInputType, DateInputType.Time)
            .Add(x => x.FormatCulture, BritishEnglish));

        cut.Find("input").Change("16:00");

        value.Should().Be(new DateTime(2026, 3, 15, 16, 0, 0));
        value!.Value.Kind.Should().Be(DateTimeKind.Local);

        // Text that names a date is an edit of the date too.
        cut.Find("input").Change("20/03/2026 17:00");

        value.Should().Be(new DateTime(2026, 3, 20, 17, 0, 0));
    }

    [Fact]
    public void TypedTime_OnAnEmptyField_GetsToday()
    {
        DateTime? value = null;
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.DateInputType, DateInputType.Time)
            .Add(x => x.FormatCulture, BritishEnglish));

        cut.Find("input").Change("16:00");

        value.Should().Be(DateTime.Today.AddHours(16));
    }

    [Fact]
    public void ImmediateTime_RetypedFromEmpty_KeepsTheDateFromBeforeTheEdit()
    {
        DateTime? value = new DateTime(2026, 3, 15, 14, 30, 0);
        var cut = Render<MaviInputDate<DateTime?>>(p => p
            .Bind(x => x.Value, value, v => value = v)
            .Add(x => x.DateInputType, DateInputType.Time)
            .Add(x => x.FormatCulture, BritishEnglish)
            .Add(x => x.Immediate, true));

        cut.Find("input").Focus();
        cut.Find("input").Input(string.Empty);
        cut.Find("input").Input("16:00");
        cut.Find("input").Change("16:00");

        value.Should().Be(new DateTime(2026, 3, 15, 16, 0, 0));
    }

    // The user didn't type the date, so a typed time is not refused for it.
    [Fact]
    public void TypedTime_DoesNotCheckTheKeptDateAgainstMinAndMax()
    {
        var (value, editContext, cut) = RenderBounded(new DateTime(2026, 4, 15, 14, 30, 0), DateInputType.Time);

        cut.Find("input").Change("16:00");

        value().Should().Be(new DateTime(2026, 4, 15, 16, 0, 0));
        editContext.GetValidationMessages().Should().BeEmpty();
    }

    // Retyping the bound date in another format renders the same value, which must still replace the typed text.
    [Fact]
    public void TypedText_IsReplacedByTheDisplayFormatOnCommit()
    {
        var value = new DateTime(2026, 3, 15);
        var cut = Render<MaviInputDate<DateTime>>(p => p.Bind(x => x.Value, value, v => value = v));

        ValueBinding.ChangeUpdatesValue(Renderer, cut.FindComponent<MaviFieldShell<DateTime>>().ComponentId).Should().BeTrue();
    }

    private sealed class RangedModel
    {
        [System.ComponentModel.DataAnnotations.Range(typeof(DateTime), "2000-01-10", "2010-12-31",
            ParseLimitsInInvariantCulture = true, ErrorMessage = "Pick a day of the noughties.")]
        public DateTime? Day { get; set; }
    }

    private sealed class DateModel
    {
        public DateTime Start { get; set; }
    }
}
