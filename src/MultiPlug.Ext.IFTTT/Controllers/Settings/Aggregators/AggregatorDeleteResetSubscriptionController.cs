using System.Linq;
using MultiPlug.Base.Attribute;
using MultiPlug.Base.Http;

namespace MultiPlug.Ext.IFTTT.Controllers.Settings.Aggregators
{
    [Route("aggregators/aggregator/resetsubscription/delete/")]
    public class AggregatorDeleteResetSubscriptionController : SettingsApp
    {
        public Response Post(string id, string subid)
        {
            var Search = Core.Instance.Aggregators.FirstOrDefault(s => s.Guid == id);

            if (Search != null)
            {
                if (Search.DeleteResetSubscription(subid))
                {
                    return new Response
                    {
                        StatusCode = System.Net.HttpStatusCode.Moved,
                        Location = Context.Referrer
                    };
                }
            }

            return new Response
            {
                StatusCode = System.Net.HttpStatusCode.NotFound,
                Location = Context.Referrer
            };
        }
    }
}