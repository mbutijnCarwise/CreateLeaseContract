namespace CW2.PlaywrightTests.Models;
public class Overeenkomst(string huurder, Categorie categorie, string autoOmschrijving, Brandstof brandstof)
    : MobilityTransaction(huurder, categorie, autoOmschrijving, brandstof)
{
    int BeginStand { get; set; }
}