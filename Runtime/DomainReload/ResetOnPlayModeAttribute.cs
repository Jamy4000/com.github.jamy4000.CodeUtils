using System;

namespace CodeUtils
{
    /// <summary>
    /// Marks a class whose static state must be reset when entering Play mode with
    /// Domain Reload disabled.
    /// <para>
    /// The named method must be static and parameterless. It is invoked by
    /// <c>CodeUtils.EditorUtils.DomainReloadGuard</c>, which lives in the Editor assembly.
    /// </para>
    /// <para>
    /// This attribute lives in the runtime assembly on purpose: it is applied to runtime
    /// types, and a runtime assembly cannot reference an Editor-only one without breaking
    /// player builds.
    /// </para>
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = true, AllowMultiple = true)]
    public sealed class ResetOnPlayModeAttribute : Attribute
    {
        /// <summary>
        /// Method name to be called on Domain Reload, must be static.
        /// </summary>
        public string ResetMethodName { get; private set; }

        public ResetOnPlayModeAttribute(string resetMethod)
        {
            ResetMethodName = resetMethod;
        }
    }
}
