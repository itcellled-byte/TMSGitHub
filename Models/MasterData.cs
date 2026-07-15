namespace TMS.Web.Models
{
    public class District
    {
        public int DistrictId { get; set; }
        public string DistrictName { get; set; } = string.Empty;

        public int? RegionId { get; set; }
        public Region? Region { get; set; }
    }

    /// <summary>Groups districts into administrative regions. Assign districts to a region
    /// via Master Management once regions are created here — no groupings are pre-seeded,
    /// since the actual regional divisions weren't specified.</summary>
    public class Region
    {
        public int RegionId { get; set; }
        public string RegionName { get; set; } = string.Empty;
    }

    public class Taluka
    {
        public int TalukaId { get; set; }
        public int DistrictId { get; set; }
        public District? District { get; set; }
        public string TalukaName { get; set; } = string.Empty;
    }

    public class City
    {
        public int CityId { get; set; }
        public int DistrictId { get; set; }
        public District? District { get; set; }
        public int TalukaId { get; set; }
        public Taluka? Taluka { get; set; }
        public string CityName { get; set; } = string.Empty;
    }

    public enum OfficeType
    {
        ITI = 1,
        RegionalDeputyDirector = 2,
        HeadOffice = 3
    }

    public class Office
    {
        public int OfficeId { get; set; }
        public string OfficeName { get; set; } = string.Empty;
        public OfficeType OfficeType { get; set; }

        public int DistrictId { get; set; }
        public District? District { get; set; }
        public int TalukaId { get; set; }
        public Taluka? Taluka { get; set; }
        public int CityId { get; set; }
        public City? City { get; set; }

        public bool IsDDO { get; set; }
        public bool IsMahilaITI { get; set; }
        public bool IsNodalITI { get; set; }
        public bool IsPhITI { get; set; }

    }

    /// <summary>A cadre (e.g. "Skill Development Cadre", "Employment Cadre"). Employees share
    /// one common table across all cadres, distinguished by this field.</summary>
    public class Cadre
    {
        public int CadreId { get; set; }
        public string CadreName { get; set; } = string.Empty;
    }

    /// <summary>A separate office list scoped to Employment Cadre posts — kept as its own
    /// master (not a value in the existing Office table) since Post Management (Emp) needs
    /// its own office list, independent of the ITI-based Office master.</summary>
    public class OfficeEmp
    {
        public int OfficeEmpId { get; set; }
        public string OfficeName { get; set; } = string.Empty;

        public int DistrictId { get; set; }
        public District? District { get; set; }
        public int TalukaId { get; set; }
        public Taluka? Taluka { get; set; }
        public int CityId { get; set; }
        public City? City { get; set; }
    }
}
