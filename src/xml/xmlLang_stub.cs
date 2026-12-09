// Linux-Port: Minimalersatz fuer GWconfig.xml.xmlLang. Das Original laedt
// Sprachdateien, Flags (System.Drawing) und die Registry - unter Linux nicht
// verfuegbar. Fuer die Debug-Textauflösung genuegt getById.
namespace GWconfig.xml;

public class xmlLang
{
    public string getById(int id)
    {
        return "[" + id + "]";
    }

    public string getById(int id, params object[] args)
    {
        return "[" + id + "]";
    }
}
