using System;

namespace Termorai.Dtos.Holidays;

public record HolidayDto(Guid Id, DateOnly Date, string Name);
