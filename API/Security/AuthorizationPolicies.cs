namespace API.Security;

public static class AuthorizationPolicies
{
    public const string SuperAdminOnly = "SuperAdminOnly";
    public const string ProfesorOrSuperAdmin = "ProfesorOrSuperAdmin";
    public const string OrganizadorDeEtapa = "OrganizadorDeEtapa";
}
