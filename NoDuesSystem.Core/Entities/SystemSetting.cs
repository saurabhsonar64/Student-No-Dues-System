namespace NoDuesSystem.Core.Entities;

public class SystemSetting
{
    public int Id { get; set; }
    public string SettingKey { get; set; } = string.Empty;
    public string? SettingValue { get; set; }
    public string? Description { get; set; }
    public string DataType { get; set; } = "String";
    public bool IsEditable { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Helper methods for type conversion
    public T GetValue<T>()
    {
        if (string.IsNullOrEmpty(SettingValue))
            return default(T)!;

        return DataType.ToLower() switch
        {
            "boolean" => (T)(object)bool.Parse(SettingValue),
            "integer" => (T)(object)int.Parse(SettingValue),
            "decimal" => (T)(object)decimal.Parse(SettingValue),
            "datetime" => (T)(object)DateTime.Parse(SettingValue),
            _ => (T)(object)SettingValue
        };
    }

    public void SetValue<T>(T value)
    {
        SettingValue = value?.ToString();
        UpdatedAt = DateTime.UtcNow;
    }
}
