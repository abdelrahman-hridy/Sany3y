using Sany3y.Api.Models;
using NetTopologySuite.Geometries;

namespace Sany3y.Api.dtos;

public record ML_Input(
    Categories CategoryId,
    SubCategories SubCategoryId,
    float AvgDistance,
    AreaLabel AreaLabel
);

public record ML_Output(
    decimal BenchmarkPrice
);

//dto from some of the Request data
public record CustomerRequest(
    Guid RequestId,
    Guid CustomerId,
    Point Location,
    Categories CategoryId,
    SubCategories SubCategoryId,
    float AvgDistance,
    AreaLabel AreaLabel
);

public record CustomerRequestEnd(
    decimal CustomerOfferPrice
);

//dto from the bid data
public record TechnicianBid(
    decimal Price,
    short EtaMinutes
);
