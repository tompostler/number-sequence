using System.Net;

namespace number_sequence.Utilities
{
    /// <summary>
    /// The chiro Logic Apps reply 200 from a Response action placed after their real work.
    /// Without that action, the trigger replies 202 as soon as the run starts, before the work has happened, so a 202 counted as success would mark rows done whether or not the work succeeded.
    /// </summary>
    public static class LogicAppResponse
    {
        public static void EnsureCompleted(HttpResponseMessage response)
        {
            if (response.StatusCode == HttpStatusCode.Accepted)
            {
                throw new HttpRequestException("The Logic App replied 202 before finishing its run, so it is missing the Response action after its work.", null, response.StatusCode);
            }
            if (response.StatusCode != HttpStatusCode.OK)
            {
                throw new HttpRequestException($"The Logic App replied {(int)response.StatusCode} {response.StatusCode} instead of 200.", null, response.StatusCode);
            }
        }
    }
}
