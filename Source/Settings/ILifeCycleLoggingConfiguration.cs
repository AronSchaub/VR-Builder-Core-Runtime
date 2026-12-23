using VRBuilder.Core.Configuration;
using VRBuilder.Core.Runtime.Registry;

namespace VRBuilder.Core.Utils.Logging
{
    /// <summary>
    /// Configures which lifecycle events are forwarded to the logger.
    /// </summary>
    public interface ILifeCycleLoggingConfiguration
    {
        /// <summary>
        /// <c>true</c> to log behavior lifecycle events.
        /// </summary>
        bool LogBehaviors { get; }

        /// <summary>
        /// <c>true</c> to log condition lifecycle events.
        /// </summary>
        bool LogConditions { get; }

        /// <summary>
        /// <c>true</c> to log chapter lifecycle events.
        /// </summary>
        bool LogChapters { get; }

        /// <summary>
        /// <c>true</c> to log step lifecycle events.
        /// </summary>
        bool LogSteps { get; }

        /// <summary>
        /// <c>true</c> to log transition lifecycle events.
        /// </summary>
        bool LogTransitions { get; }

        /// <summary>
        /// <c>true</c> to log data property change events.
        /// </summary>
        bool LogDataPropertyChanges { get; }

        /// <summary>
        /// <c>true</c> to log lock state changes.
        /// </summary>
        bool LogLockState { get; }
    }

#nullable enable
    /// <summary>
    /// Gives the life-cycle logging settings of the runtime service. Entities can be built and run
    /// without services, so nothing is logged when no runtime service or no settings are available.
    /// </summary>
    public static class LifeCycleLoggingSettings
    {
        private static readonly ILifeCycleLoggingConfiguration NothingLogged = new NoLifeCycleLogging();

        /// <summary>
        /// The current life-cycle logging settings, or a configuration that logs nothing.
        /// </summary>
        public static ILifeCycleLoggingConfiguration Current
        {
            get
            {
                if (ServiceRegistry.Has<IRuntimeService>())
                {
                    ILifeCycleLoggingConfiguration? settings = ServiceRegistry.Get<IRuntimeService>().LifeCycleLogging;
                    if (settings is not null)
                    {
                        return settings;
                    }
                }

                return NothingLogged;
            }
        }

        private sealed class NoLifeCycleLogging : ILifeCycleLoggingConfiguration
        {
            public bool LogBehaviors => false;

            public bool LogConditions => false;

            public bool LogChapters => false;

            public bool LogSteps => false;

            public bool LogTransitions => false;

            public bool LogDataPropertyChanges => false;

            public bool LogLockState => false;
        }
    }
#nullable restore
}