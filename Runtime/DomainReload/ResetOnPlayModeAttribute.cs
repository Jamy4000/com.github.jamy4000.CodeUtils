#if UNITY_EDITOR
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
    /// Editor-only: the whole file is compiled out of player builds, so nothing here ships.
    /// It still has to live in the runtime assembly rather than the Editor one, because it is
    /// applied to runtime types and a runtime assembly cannot reference an Editor-only
    /// assembly without breaking player builds.
    /// </para>
    /// <para>
    /// Every usage must therefore be guarded with <c>#if UNITY_EDITOR</c> as well.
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
#endif
