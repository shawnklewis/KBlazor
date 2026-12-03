using KBlazor.Attributes;
using KBlazor.Models;
using Xunit;

namespace KBlazor.Showcase.Tests;

/// <summary>
/// A column that shows a date as text (a range such as "4-18 February 2027") can point its [SortAndFilterOn] FilterPath at
/// the date behind it, and then filters as a date: the On or After / On or Before pickers, applied to that date.
/// </summary>
public class DateFilterPathTests
{
    private sealed class Row
    {
        public string Name { get; set; } = string.Empty;

        [SortAndFilterOn(FilterPath = nameof(From), SortPath = nameof(From))]
        public string Dates { get; set; } = string.Empty;

        [SortAndFilterOn(FilterPath = nameof(Start))]
        public string StartText { get; set; } = string.Empty;

        [SortAndFilterOn(FilterPath = nameof(Name))]
        public string Label { get; set; } = string.Empty;

        [SortAndFilterOn(FilterPath = nameof(OwnerId))]
        public string Owner { get; set; } = string.Empty;

        public DateTime? From { get; set; }
        public DateTime Start { get; set; }
        public Guid OwnerId { get; set; }
    }

    private static PropertySetting Column(string name) => new()
    {
        PropertyInfo = typeof(Row).GetProperty(name)!,
        Name = name,
    };

    private static List<Row> Filter(IEnumerable<Row> rows, PropertySetting column)
    {
        var setting = new ListViewSetting();
        setting.DisplaySettings.Add(column);
        return rows.AsQueryable().ApplyFilter(setting).ToList();
    }

    private static Row At(string name, DateTime? from) => new() { Name = name, From = from, Start = from ?? default };

    [Fact]
    public void Text_column_with_a_date_filter_path_filters_as_a_date()
    {
        Assert.True(Column(nameof(Row.Dates)).FiltersAsDate);
        Assert.True(Column(nameof(Row.StartText)).FiltersAsDate);
    }

    [Fact]
    public void Text_column_with_a_text_or_id_filter_path_still_filters_as_text()
    {
        Assert.False(Column(nameof(Row.Label)).FiltersAsDate);
        Assert.False(Column(nameof(Row.Owner)).FiltersAsDate);
        Assert.False(Column(nameof(Row.Name)).FiltersAsDate);
    }

    [Fact]
    public void Picked_dates_filter_on_the_date_behind_the_text_inclusive_and_skip_rows_without_one()
    {
        var jan = At("jan", new DateTime(2027, 1, 31));
        var feb1 = At("feb1", new DateTime(2027, 2, 1));
        var feb28 = At("feb28", new DateTime(2027, 2, 28));
        var mar = At("mar", new DateTime(2027, 3, 1));
        var none = At("none", null);

        var column = Column(nameof(Row.Dates));
        column.GreaterThanDate = new DateTime(2027, 2, 1);
        column.LessThanDate = new DateTime(2027, 2, 28);

        Assert.Equal(new[] { "feb1", "feb28" }, Filter(new[] { jan, feb1, feb28, mar, none }, column).Select(r => r.Name));
    }

    [Fact]
    public void One_picked_date_is_open_ended()
    {
        var column = Column(nameof(Row.StartText));
        column.GreaterThanDate = new DateTime(2027, 2, 1);

        var rows = new[] { At("jan", new DateTime(2027, 1, 31)), At("mar", new DateTime(2027, 3, 1)) };

        Assert.Equal(new[] { "mar" }, Filter(rows, column).Select(r => r.Name));
    }

    [Fact]
    public void Filter_string_round_trips_as_a_date_range()
    {
        var column = Column(nameof(Row.Dates));
        column.Filter = "2027-02-01,2027-02-28";

        Assert.Equal(new DateTime(2027, 2, 1), column.GreaterThanDate);
        Assert.Equal(new DateTime(2027, 2, 28), column.LessThanDate);
        Assert.Equal("2027-02-01,2027-02-28", column.Filter);
    }

    [Fact]
    public void Relative_date_filters_the_date_behind_the_text()
    {
        var column = Column(nameof(Row.Dates));
        column.Filter = "Today";

        var rows = new[] { At("today", DateTime.Today), At("last year", DateTime.Today.AddYears(-1)) };

        Assert.Equal(new[] { "today" }, Filter(rows, column).Select(r => r.Name));
    }
}
