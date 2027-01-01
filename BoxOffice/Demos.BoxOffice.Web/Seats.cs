namespace Demos.BoxOffice.Web;

// Numbers of seats in words: "1 seat", "2 seats".
public static class Seats
{
    public static string Count(int seats) => seats == 1 ? "1 seat" : $"{seats} seats";
}
