namespace Catalog.Domain.Entities;

/// <summary>Persona que vende (ED-09, R13I). Tabla Employees del modelo.</summary>
public class Employee
{
    public int EmployeeId { get; set; }

    /// <summary>Apellidos; obligatorio, hasta 20 caracteres (I1).</summary>
    public string LastName { get; set; } = string.Empty;

    /// <summary>Nombres; obligatorio, hasta 10 caracteres.</summary>
    public string FirstName { get; set; } = string.Empty;

    public string? Title { get; set; }

    public string? TitleOfCourtesy { get; set; }

    public DateOnly? BirthDate { get; set; }

    public DateOnly? HireDate { get; set; }

    public string? Address { get; set; }

    public string? City { get; set; }

    public string? Region { get; set; }

    public string? PostalCode { get; set; }

    public string? Country { get; set; }

    public string? HomePhone { get; set; }

    public string? Extension { get; set; }

    /// <summary>URL de la foto (S-04).</summary>
    public string? Photo { get; set; }

    public string? Notes { get; set; }

    /// <summary>Jefe del empleado; vacío en quien no reporta a nadie.</summary>
    public int? ReportsTo { get; set; }

    public Employee? Manager { get; set; }
}
