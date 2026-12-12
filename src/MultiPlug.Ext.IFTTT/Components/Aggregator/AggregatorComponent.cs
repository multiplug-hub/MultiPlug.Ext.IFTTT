using System;
using System.Collections.Generic;
using System.Linq;
using System.Timers;
using MultiPlug.Base.Exchange;
using MultiPlug.Ext.IFTTT.Models.Components.Aggregator;
using MultiPlug.Ext.IFTTT.Models.Exchange;

namespace MultiPlug.Ext.IFTTT.Components.Aggregator
{
    public class AggregatorComponent : AggregatorProperties
    {
        private object m_Lock = new object();

        public event Action EventsUpdated;
        public event Action SubscriptionsUpdated;

        private System.Timers.Timer m_ResetTimer;

        public AggregatorComponent(string theGuid)
        {
            AggregatedSubscriptions = new AggregatorSubscription[0];
            ResetSubscriptions = new Subscription[0];
            Event = new Event { Guid = theGuid, Id = "IFTTT.Aggregator." + System.Guid.NewGuid().ToString().Substring(9, 4), Description = "Aggregator", Group = "Aggregators" };
            ResetTimerDuration = 0;
            m_ResetTimer = new System.Timers.Timer();
            m_ResetTimer.Elapsed += new ElapsedEventHandler(ResetTimerElapsed);
            m_ResetTimer.AutoReset = false;
        }

        internal void UpdateProperties(AggregatorProperties theNewProperties)
        {
            bool SuUpdated = false;
            bool EvUpdated = false;

            if(theNewProperties.Event != null)
            {
                if(Event.Merge(Event, theNewProperties.Event, false, false))
                {
                    EvUpdated = true;
                }
            }

            if(theNewProperties.ResetTimerDuration != null && theNewProperties.ResetTimerDuration != ResetTimerDuration)
            {
                ResetTimerDuration = theNewProperties.ResetTimerDuration;

                m_ResetTimer.Stop();

                if(ResetTimerDuration > 0)
                {
                    m_ResetTimer.Enabled = true; // Known Bug https://github.com/dotnet/runtime/issues/98280
                    m_ResetTimer.Interval = ResetTimerDuration.Value;
                    m_ResetTimer.Enabled = false;
                }
            }

            if (theNewProperties.AggregatedSubscriptions != null)
            {
                List<AggregatorSubscription> NewAggregatorSubscriptions = new List<AggregatorSubscription>();

                foreach (AggregatorSubscription NewAggregatorSubscription in theNewProperties.AggregatedSubscriptions)
                {
                    AggregatorSubscription Search = null;

                    if (string.IsNullOrEmpty(NewAggregatorSubscription.Guid) == false)
                    {
                        Search = AggregatedSubscriptions.FirstOrDefault(Subscription => Subscription.Guid == NewAggregatorSubscription.Guid);
                    }

                    if (Search == null)
                    {
                        Search = new AggregatorSubscription
                        {
                            Guid = string.IsNullOrEmpty(NewAggregatorSubscription.Guid) ? System.Guid.NewGuid().ToString() :  string.Copy(NewAggregatorSubscription.Guid)
                        };

                        Search.PayloadStored += OnPayloadStored;

                        NewAggregatorSubscriptions.Add(Search);
                    }

                    if (AggregatorSubscription.Merge(Search, NewAggregatorSubscription))
                    {
                        SuUpdated = true;
                    }
                }

                if(NewAggregatorSubscriptions.Any())
                {
                    AggregatedSubscriptions = AggregatedSubscriptions.Concat(NewAggregatorSubscriptions).ToArray();
                }

                if (SuUpdated)
                {
                    UpdateEventSubjects();
                    EvUpdated = true;
                }
            }

            if (theNewProperties.ResetSubscriptions != null)
            {
                List<Subscription> NewResetSubscriptions = new List<Subscription>();

                foreach (Subscription NewResetSubscription in theNewProperties.ResetSubscriptions)
                {
                    Subscription Search = null;

                    if (string.IsNullOrEmpty(NewResetSubscription.Guid) == false)
                    {
                        Search = ResetSubscriptions.FirstOrDefault(Subscription => Subscription.Guid == NewResetSubscription.Guid);
                    }

                    if (Search == null)
                    {
                        Search = new Subscription
                        {
                            Guid = string.IsNullOrEmpty(NewResetSubscription.Guid) ? System.Guid.NewGuid().ToString() : string.Copy(NewResetSubscription.Guid)
                        };

                        Search.Event += OnReset;

                        NewResetSubscriptions.Add(Search);
                    }

                    if (Subscription.Merge(Search, NewResetSubscription))
                    {
                        SuUpdated = true;
                    }
                }

                if (NewResetSubscriptions.Any())
                {
                    ResetSubscriptions = ResetSubscriptions.Concat(NewResetSubscriptions).ToArray();
                }
            }

            if (EvUpdated)
            {
                EventsUpdated?.Invoke();
            }

            if (SuUpdated)
            {
                SubscriptionsUpdated?.Invoke();
            }
        }

        private void UpdateEventSubjects()
        {
            string[] SubjectsNames = new string[AggregatedSubscriptions.Length];
            for (int i = 0; i < AggregatedSubscriptions.Length; i++)
            {
                SubjectsNames[i] = AggregatedSubscriptions[i].SubjectName == null ? i.ToString() : AggregatedSubscriptions[i].SubjectName;
            }
            Event.Subjects = SubjectsNames;
        }

        private void OnPayloadStored()
        {
            lock (m_Lock)
            {
                if (AggregatedSubscriptions.All(s => s.StoredPayloadSubject != null))
                {
                    m_ResetTimer.Stop();

                    PayloadSubject[] Subjects = AggregatedSubscriptions.Select(s => s.StoredPayloadSubject).ToArray();

                    Array.ForEach(AggregatedSubscriptions, s => s.Reset());

                    Event.Invoke(new Payload
                    (
                        Event.Id,
                        Subjects
                    ));
                }
                else
                {
                    if(ResetTimerDuration > 0 && m_ResetTimer.Enabled == false)
                    {
                        m_ResetTimer.Start();
                    }
                }
            }
        }

        private void ResetTimerElapsed(object sender, ElapsedEventArgs e)
        {
            OnReset(null);
        }

        private void OnReset(SubscriptionEvent obj)
        {
            lock (m_Lock)
            {
                m_ResetTimer.Stop();
                Array.ForEach(AggregatedSubscriptions, s => s.Reset());
            }
        }

        internal bool DeleteAggregatedSubscription(string theSubscriptionGuid)
        {
            var Search = AggregatedSubscriptions.FirstOrDefault(Subscription => Subscription.Guid == theSubscriptionGuid);

            if (Search != null)
            {
                Search.DisconnectEvent();
                Search.PayloadStored -= OnPayloadStored;
                var list = AggregatedSubscriptions.ToList();
                list.Remove(Search);
                AggregatedSubscriptions = list.ToArray();
                UpdateEventSubjects();
                EventsUpdated?.Invoke();
                SubscriptionsUpdated?.Invoke();
                return true;
            }

            return false;
        }

        internal bool DeleteResetSubscription(string theSubscriptionGuid)
        {
            var Search = ResetSubscriptions.FirstOrDefault(Subscription => Subscription.Guid == theSubscriptionGuid);

            if (Search != null)
            {
                Search.Event -= OnReset;
                var list = ResetSubscriptions.ToList();
                list.Remove(Search);
                ResetSubscriptions = list.ToArray();
                SubscriptionsUpdated?.Invoke();
                return true;
            }

            return false;
        }
    }
}
