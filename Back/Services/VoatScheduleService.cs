using System.Net;
using System.Text.RegularExpressions;
using Back.DTOs;
using Microsoft.Extensions.Caching.Memory;

namespace Back.Services;

public class VoatScheduleService(HttpClient http, IMemoryCache cache)
{
    private const string StopsPath = "station";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);

    private static readonly Regex StopPattern = new(
        @"href=""station/(?<id>\d+)[^""]*""[^>]*>.*?<p class=""ost_n_t"">(?<name>[^<]+)</p><p class=""vid_tr_t"">(?<transport>[^<]+)</p>",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex BlockPattern = new(
        @"<div id=""napr_(?<direction>\d+)_(?<routeId>\d+)""",
        RegexOptions.Compiled);

    private static readonly Regex TitlePattern = new(
        @"class=""marshcard-title"">(?<title>[^<]+)</h4>",
        RegexOptions.Compiled);

    private static readonly Regex DescriptionPattern = new(
        @"class=""text_info_marsh[^""]*"">(?<description>[^<]+)</p>",
        RegexOptions.Compiled);

    private static readonly Regex TimePattern = new(
        @"<span id=""[^""]*"" class=""tmh"">(?<hour>\d{1,2})</span><button id=""[^""]*"" name=""signal=[^""]*""(?<attributes>[^>]*)>(?<minute>\d{1,2})</button>",
        RegexOptions.Compiled);

    private static readonly Regex RouteNumberPattern = new(@"№\s*(?<number>.+)$", RegexOptions.Compiled);

    private static readonly Regex FarePattern = new(
        @"Стоимость билета.*?<b>(?<conductor>\d+[.,]\d+)р</b>.*?<b>(?<driver>\d+[.,]\d+)р</b>",
        RegexOptions.Compiled | RegexOptions.Singleline);

    private static readonly Regex ExpressFarePattern = new(
        @"26[АA]-?[ТT].{0,120}?(?<value>\d+(?:[.,]\d+)?)\s*руб",
        RegexOptions.Compiled | RegexOptions.Singleline);

    public async Task<List<VoatStopDto>> GetStopsAsync(string? search = null)
    {
        var stops = await cache.GetOrCreateAsync("voat:stops", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            var html = await GetHtmlAsync(StopsPath);
            return ParseStops(html);
        }) ?? [];

        if (string.IsNullOrWhiteSpace(search))
            return stops;

        return stops
            .Where(x => x.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase))
            .ToList();
    }

    public async Task<VoatScheduleDto?> GetScheduleAsync(
        int stopId,
        DateOnly date,
        int? directionId = null,
        int? routeId = null)
    {
        var stop = (await GetStopsAsync()).FirstOrDefault(x => x.Id == stopId);
        if (stop is null)
            return null;

        var items = ParseSchedule(await GetStationHtmlAsync(stopId));
        if (directionId.HasValue)
            items = items.Where(x => x.DirectionId == directionId.Value).ToList();
        if (routeId.HasValue)
            items = items.Where(x => x.RouteId == routeId.Value).ToList();

        return new VoatScheduleDto(stop, date.ToString("yyyy-MM-dd"), items);
    }

    public async Task<List<VoatRouteOptionDto>?> GetRoutesAsync(int stopId)
    {
        var stop = (await GetStopsAsync()).FirstOrDefault(x => x.Id == stopId);
        if (stop is null)
            return null;

        return ParseSchedule(await GetStationHtmlAsync(stopId))
            .GroupBy(x => new { x.RouteId, x.DirectionId, x.RouteNumber, x.RouteName, x.RouteDescription, x.Direction, x.Transport })
            .Select(group => new VoatRouteOptionDto(
                group.Key.RouteId,
                group.Key.DirectionId,
                group.Key.RouteNumber,
                group.Key.RouteName,
                group.Key.RouteDescription,
                group.Key.Direction,
                group.Key.Transport))
            .OrderBy(x => x.RouteNumber, StringComparer.CurrentCulture)
            .ThenBy(x => x.DirectionId)
            .ToList();
    }

    public async Task<VoatFareDto?> GetFareAsync() =>
        await cache.GetOrCreateAsync("voat:fare", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return ParseFare(await GetHtmlAsync("/"));
        });

    private static VoatFareDto? ParseFare(string html)
    {
        var fare = FarePattern.Match(html);
        var express = ExpressFarePattern.Match(html);

        if (!fare.Success && !express.Success)
            return null;

        return new VoatFareDto(
            fare.Success ? ParseMoney(fare.Groups["conductor"].Value) : null,
            fare.Success ? ParseMoney(fare.Groups["driver"].Value) : null,
            express.Success ? ParseMoney(express.Groups["value"].Value) : null);
    }

    private static decimal? ParseMoney(string value) =>
        decimal.TryParse(value.Replace(',', '.'), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var result)
            ? result
            : null;

    private async Task<string> GetStationHtmlAsync(int stopId) =>
        await cache.GetOrCreateAsync($"voat:station:{stopId}", async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;
            return await GetHtmlAsync($"station/{stopId}");
        }) ?? string.Empty;

    private async Task<string> GetHtmlAsync(string path)
    {
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                return await http.GetStringAsync(path);
            }
            catch when (attempt < 2)
            {
                await Task.Delay(400 * (attempt + 1));
            }
        }
    }

    private static List<VoatStopDto> ParseStops(string html) =>
        StopPattern.Matches(html)
            .Select(match => new VoatStopDto(
                int.Parse(match.Groups["id"].Value),
                Decode(match.Groups["name"].Value),
                Decode(match.Groups["transport"].Value)))
            .Where(x => x.Transport.Contains("автобус", StringComparison.CurrentCultureIgnoreCase)
                || x.Transport.Contains("троллейбус", StringComparison.CurrentCultureIgnoreCase))
            .GroupBy(x => x.Id)
            .Select(group => group.First())
            .OrderBy(x => x.Name, StringComparer.CurrentCulture)
            .ToList();

    private static List<VoatScheduleItemDto> ParseSchedule(string html)
    {
        var items = new List<VoatScheduleItemDto>();

        foreach (var chunk in Regex.Split(html, @"(?=<div id=""napr_\d+_\d+"")"))
        {
            var block = BlockPattern.Match(chunk);
            var titleMatch = TitlePattern.Match(chunk);
            if (!block.Success || !titleMatch.Success)
                continue;

            var title = Decode(titleMatch.Groups["title"].Value);
            var isBus = title.StartsWith("Автобус", StringComparison.CurrentCultureIgnoreCase);
            var isTrolleybus = title.StartsWith("Троллейбус", StringComparison.CurrentCultureIgnoreCase);
            if (!isBus && !isTrolleybus)
                continue;

            var transport = isTrolleybus ? "trolleybus" : "bus";
            var numberMatch = RouteNumberPattern.Match(title);
            var routeNumber = numberMatch.Success ? numberMatch.Groups["number"].Value.Trim() : string.Empty;
            var descriptionMatch = DescriptionPattern.Match(chunk);
            var description = descriptionMatch.Success ? Decode(descriptionMatch.Groups["description"].Value) : string.Empty;
            var directionId = int.Parse(block.Groups["direction"].Value);
            var routeId = int.Parse(block.Groups["routeId"].Value);
            var direction = $"Направление {directionId}";

            foreach (Match timeMatch in TimePattern.Matches(chunk))
            {
                var hour = int.Parse(timeMatch.Groups["hour"].Value);
                var minute = int.Parse(timeMatch.Groups["minute"].Value);
                var attributes = timeMatch.Groups["attributes"].Value;
                var note = attributes.Contains("naobed", StringComparison.CurrentCultureIgnoreCase)
                    ? "на обед"
                    : attributes.Contains("vpark", StringComparison.CurrentCultureIgnoreCase)
                        ? "в парк"
                        : string.Empty;

                if (hour < 4)
                    note = string.IsNullOrEmpty(note) ? "ночной рейс" : $"{note}; ночной рейс";

                items.Add(new VoatScheduleItemDto(
                    routeId,
                    directionId,
                    routeNumber,
                    title,
                    description,
                    direction,
                    new TimeOnly(hour % 24, minute).ToString("HH:mm"),
                    note,
                    transport));
            }
        }

        return items.OrderBy(x => x.Time, StringComparer.Ordinal).ToList();
    }

    private static string Decode(string value) =>
        WebUtility.HtmlDecode(value).Replace("\u00a0", " ").Trim();
}
