namespace SmartPantry.Preferences;

/// <summary>Resultado del contraste entre un producto y las preferencias del usuario (RF-12 / RN-02).</summary>
public enum CompatibilityStatus
{
    /// <summary>El producto tiene datos y no coincide con ningún término vigilado.</summary>
    NoWarnings = 1,

    /// <summary>Se detectaron alérgenos/ingredientes vigilados por el usuario.</summary>
    HasWarnings = 2,

    /// <summary>RN-02: el producto no informa ingredientes ni alérgenos, no se puede verificar.</summary>
    Unverifiable = 3
}
