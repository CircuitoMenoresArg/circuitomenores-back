namespace API.Security;

public static class AuthorizationPolicies
{
    public const string SuperAdminOnly = "SuperAdminOnly";
    public const string ProfesorOrSuperAdmin = "ProfesorOrSuperAdmin";
    public const string OrganizadorDeEtapa = "OrganizadorDeEtapa";
    public const string PlanilleroRole = "Planillero";
    public const string PlanilleroOnly = "PlanilleroOnly";
    public const string PlanilleroPinRateLimit = "PlanilleroPin";
    public const string AuthLoginRateLimit = "AuthLogin";
}
