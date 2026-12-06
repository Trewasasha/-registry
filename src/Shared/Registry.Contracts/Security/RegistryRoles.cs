namespace Registry.Contracts.Security;

/// <summary>Имена ролей RBAC (ТЗ, п. 4.1.1.1). Совпадают со значениями в таблице role.</summary>
public static class RegistryRoles
{
    public const string Administrator = "Administrator";
    public const string RegistryEmployee = "RegistryEmployee";
    public const string ScheduleManager = "ScheduleManager";
    public const string Manager = "Manager";

    public const string AdministratorOrRegistry = Administrator + "," + RegistryEmployee;
    public const string AdministratorOrScheduleManager = Administrator + "," + ScheduleManager;
    
}
