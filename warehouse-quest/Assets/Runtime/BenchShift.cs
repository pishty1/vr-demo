using System;

namespace FirstShift
{
    [Serializable] public struct RouteResponse
    {
        public string action, utc;
        public bool hinted;
    }

    public static class BenchShift
    {
        public const string BlockedFirst = "blocked-first", ClearFirst = "clear-first";
        public static bool Paired(RunData visit) => visit != null &&
            (visit.shiftOrder == BlockedFirst || visit.shiftOrder == ClearFirst);
        public static string Condition(string order, int visit) =>
            (order == BlockedFirst) == (visit == 1) ? "blocked" : "clear";
        public static bool ValidLocation(string value) => value == "a" || value == "b";
        public static bool ValidObservation(string value) => value == "pallet" || value == "carton" || value == "clear";
        public static string Location(string value) => value == "a" ? "Bench A walkway" : "Bench B walkway";
        public static string Observation(string value) => value == "pallet" ? "Pallet across the walkway" :
            value == "carton" ? "Loose carton on the floor" : "Walkway clear";
        public static string Reply(Attempt answer) => (answer.stationCorrect ? "ack-" : "redirect-") + answer.reportLocation + "-" + answer.reportObservation;
    }
}
