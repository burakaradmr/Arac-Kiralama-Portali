using AutoMapper;
using CarRentalPortal.Models;
using CarRentalPortal.ViewModels;

namespace CarRentalPortal.Mapping;

/// <summary>
/// AutoMapper profili — hocanın MapProfile.cs düzeniyle aynı (CreateMap&lt;Entity, Model&gt;().ReverseMap()).
/// </summary>
public class MapProfile : Profile
{
    public MapProfile()
    {
        CreateMap<Brand, BrandFormViewModel>().ReverseMap();
        CreateMap<Category, CategoryFormViewModel>().ReverseMap();
        CreateMap<Customer, CustomerFormViewModel>().ReverseMap();
        CreateMap<Vehicle, VehicleFormViewModel>().ReverseMap();
        CreateMap<Rental, RentalFormViewModel>().ReverseMap();

        CreateMap<Vehicle, VehicleRowViewModel>()
            .ForMember(d => d.Brand, o => o.MapFrom(s => s.Brand != null ? s.Brand.Name : "-"))
            .ForMember(d => d.Category, o => o.MapFrom(s => s.Category != null ? s.Category.Name : "-"))
            .ForMember(d => d.RentalCount, o => o.MapFrom(s => s.Rentals != null ? s.Rentals.Count : 0));

        CreateMap<Rental, ReservationRowViewModel>()
            .ForMember(d => d.Vehicle, o => o.MapFrom(s =>
                s.Vehicle != null ? (s.Vehicle.Brand != null ? s.Vehicle.Brand.Name + " " : "") + s.Vehicle.Model : "-"))
            .ForMember(d => d.Plate, o => o.MapFrom(s => s.Vehicle != null ? s.Vehicle.Plate : "-"))
            .ForMember(d => d.StatusText, o => o.MapFrom(s => s.StatusText));

        CreateMap<Rental, RentalRowViewModel>()
            .ForMember(d => d.Vehicle, o => o.MapFrom(s =>
                s.Vehicle != null ? (s.Vehicle.Brand != null ? s.Vehicle.Brand.Name + " " : "") + s.Vehicle.Model : "-"))
            .ForMember(d => d.Plate, o => o.MapFrom(s => s.Vehicle != null ? s.Vehicle.Plate : "-"))
            .ForMember(d => d.Customer, o => o.MapFrom(s => s.Customer != null ? s.Customer.FullName : "-"))
            .ForMember(d => d.Status, o => o.MapFrom(s => s.StatusText));
    }
}
