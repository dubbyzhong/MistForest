using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;

namespace MistForest.Server.Manager
{
    public class ConnectionManager
    {
        private readonly Lock _gate = new();
        private readonly ConcurrentDictionary<string, PlayerSession> _sessions = new();

        public PlayerSession? ReplaceSession(PlayerSession newSession)
        {
            lock (_gate)
            {
                _sessions.TryGetValue(newSession.AccountId, out var oldSession);
                _sessions[newSession.AccountId] = newSession;
                return oldSession;
            }
        }

        public bool AddSession(PlayerSession session)
        {
            lock (_gate)
            {
                return _sessions.TryAdd(session.AccountId, session);
            }
        }

        public bool IsExisted(PlayerSession session)
        {
            lock (_gate)
            {
                return _sessions.TryGetValue(session.AccountId, out PlayerSession? current)
                    && ReferenceEquals(current, session);
            }
        }

        public void RemoveIfExisted(PlayerSession session)
        {
            lock (_gate)
            {
                if (
                    _sessions.TryGetValue(session.AccountId, out var oldSession)
                    && ReferenceEquals(oldSession, session)
                )
                {
                    _sessions.Remove(session.AccountId, out _);
                }
            }
        }
    }
}
