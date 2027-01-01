namespace SahneBilet.Application.DTOs.Cities;

public sealed class CityDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool HasBusTerminal { get; set; }
    public bool HasTrainStation { get; set; }
    public bool HasAirport { get; set; }
}

public sealed class CreateCityRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool HasBusTerminal { get; set; } = true;
    public bool HasTrainStation { get; set; }
    public bool HasAirport { get; set; }
}

public sealed class UpdateCityRequestDto
{
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public bool HasBusTerminal { get; set; } = true;
    public bool HasTrainStation { get; set; }
    public bool HasAirport { get; set; }
}
