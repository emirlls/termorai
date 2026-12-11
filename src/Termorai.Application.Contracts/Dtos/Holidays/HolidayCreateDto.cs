using System;

namespace Termorai.Dtos.Holidays;

public record HolidayCreateDto(DateOnly Date, string Name);
