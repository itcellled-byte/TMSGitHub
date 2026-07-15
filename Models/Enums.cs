namespace TMS.Web.Models
{
    public enum ClassType { Class1 = 1, Class2 = 2 }
    public enum PostType { Permanent = 1, Temporary = 2 }
    public enum PostStatus { Vacant = 1, Filled = 2 }
    public enum EmploymentStatus { Active = 1, Deputation = 2, LoanService = 3, Retired = 4 }

    public enum ApplicationType
    {
        PH = 1,
        HusbandWifeDependency = 2,
        Retirement = 3,
        MedicalGrounds = 4,
        MutualTransfer = 5,
        AdministrativeGrounds = 6,
        Other = 7
    }

    public enum ApplicationStatus { Draft = 1, Submitted = 2, Approved = 3, Rejected = 4 }

    public enum PostSelectionMode { VacantOnly = 1, FilledOnly = 2, Both = 3 }

    public enum TransferApplicationRequirement { Either = 0, MustHaveApplication = 1, MustNotHaveApplication = 2 }

    /// <summary>Transfer = today's vacate-and-reassign move. AdditionalCharge = employee keeps
    /// their substantive post and is also given charge of a separate VACANT post — no vacate,
    /// no displacement, open-ended until manually revoked.</summary>
    public enum MappingType { Transfer = 1, AdditionalCharge = 2 }
}
