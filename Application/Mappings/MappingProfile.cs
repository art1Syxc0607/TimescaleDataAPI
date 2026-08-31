using AutoMapper;
using TimescaleDataAPI.Application.DTOs;
using TimescaleDataAPI.Domain.Entities;
using TimescaleDataAPI.Domain.Services;

namespace TimescaleDataAPI.Application.Mappings;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Entity to DTO
        CreateMap<ValueEntity, CsvRecordDto>()
            .ForMember(dest => dest.Value, opt => opt.MapFrom(src => src.ValueMetric));

        CreateMap<ResultEntity, ResultDto>();

        // DTO to Entity
        CreateMap<CsvRecordDto, ValueEntity>()
            .ForMember(dest => dest.ValueMetric, opt => opt.MapFrom(src => src.Value));

        CreateMap<CsvRecord, ValueEntity>()
            .ForMember(dest => dest.ValueMetric, opt => opt.MapFrom(src => src.Value));

        CreateMap<FilterRequestDto, FilterRequest>();
    }
}