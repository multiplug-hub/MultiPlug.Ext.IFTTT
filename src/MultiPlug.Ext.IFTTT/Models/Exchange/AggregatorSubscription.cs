using System;
using System.Runtime.Serialization;
using MultiPlug.Base.Exchange;

namespace MultiPlug.Ext.IFTTT.Models.Exchange
{
    public class AggregatorSubscription : Subscription
    {
        [DataMember]
        public string SubjectName { get; set; }

        private object m_Lock = new object();

        internal event Action PayloadStored;

        internal PayloadSubject StoredPayloadSubject { get; private set; } = null;

        internal AggregatorSubscription()
        {
            this.Event += OnEvent;
        }

        internal void OnEvent(SubscriptionEvent obj)
        {
            if(obj.PayloadSubjects.Length > 0)
            {
                // Only store one subject, the first one, the User can select using the EventId[6] format.
                StoredPayloadSubject = new PayloadSubject(SubjectName, string.Copy(obj.PayloadSubjects[0].Value));
                PayloadStored?.Invoke();
            }
        }

        internal void Reset()
        {
            lock (m_Lock)
            {
                StoredPayloadSubject = null;
            }
        }

        internal static bool Merge(AggregatorSubscription theMerged, AggregatorSubscription theMergeFrom)
        {
            bool result = false;
            if (theMergeFrom.SubjectName != null && theMergeFrom.SubjectName != theMerged.SubjectName)
            {
                theMerged.SubjectName = theMergeFrom.SubjectName;
                result = true; // Event Subject Names need updating
            }

            return Base.Exchange.Subscription.Merge(theMerged, theMergeFrom) || result;
        }

        internal void DisconnectEvent()
        {
            this.Event -= OnEvent;
        }
    }
}
