namespace CW2.PlaywrightTests.Models;

public class MobilityTransaction(string huurder, Categorie categorie, string autoOmschrijving, Brandstof brandstof)
{
    public string Huurder { get; set; } = huurder;
    public string AutoOmschrijving { get; set; } = autoOmschrijving;
    public int Nummer { get; set; } = 0;
    public string Kenteken { get; set; } = null!;
    public string Soort { get; set; } = null!;
    public string Eenheid { get; set; } = null!;
    public Brandstof Brandstof { get; set; } = brandstof;
    public Categorie Categorie { get; set; } = categorie;
    public Aandrijving Aandrijving { get; set; }
    public VoertuigType VoertuigType { get; set; }
    public VoertuigSoort VoertuigSoort { get; set; }

}