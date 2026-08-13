using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace CodeUtils.FiniteStateMachine.Tests
{
    public enum TestStateID
    {
        A,
        B,
        C
    }

    /// <summary>
    /// Hand-driven <see cref="IFSMState{TStateEnum}"/> so tests can control every gate and
    /// observe which lifecycle calls the FSM made.
    /// </summary>
    internal sealed class FakeState : IFSMState<TestStateID>
    {
        private readonly List<TestStateID> _transitions;

        public FakeState(TestStateID stateEnum, params TestStateID[] transitions)
        {
            StateEnum = stateEnum;
            _transitions = new List<TestStateID>(transitions);
        }

        public TestStateID StateEnum { get; }

        public bool CanEnter { get; set; } = true;
        public bool CanExit { get; set; }

        /// <summary>
        /// Lets a test advertise a transition target (so the FSM subscribes to it) while still
        /// rejecting it during validation, which is the only way to reach AddPendingState's
        /// illegal-transition branch.
        /// </summary>
        public bool DenyTransitionChecks { get; set; }

        public int StartCount { get; private set; }
        public int UpdateCount { get; private set; }
        public int EndCount { get; private set; }
        public int DisposeCount { get; private set; }
        public TestStateID LastPreviousState { get; private set; }

        public bool HasEnterSubscribers => RequestEnterState != null;
        public bool HasExitSubscribers => RequestToExitCurrentState != null;

        public event Action RequestToExitCurrentState;
        public event Action<TestStateID> RequestEnterState;

        public bool CanBeEntered() => CanEnter;

        public bool CanBeExited() => CanExit;

        public bool HasPossibleTransitionsTo(TestStateID stateEnum) =>
            !DenyTransitionChecks && _transitions.Contains(stateEnum);

        public IReadOnlyList<TestStateID> GetTransitionsStates() => _transitions;

        public void StartState(TestStateID previousState)
        {
            LastPreviousState = previousState;
            StartCount++;
        }

        public void UpdateState() => UpdateCount++;

        public void EndState() => EndCount++;

        public void Dispose()
        {
            DisposeCount++;
            RequestToExitCurrentState = null;
            RequestEnterState = null;
        }

        public void RaiseRequestEnter() => RequestEnterState?.Invoke(StateEnum);

        public void RaiseRequestExit() => RequestToExitCurrentState?.Invoke();
    }

    internal sealed class TestFSM : FSM<FakeState, TestStateID>
    {
        public TestFSM(FakeState defaultState, List<FakeState> states) : base(defaultState, states)
        {
        }
    }

    /// <summary>
    /// Captures the value of a field assigned in the derived constructor body, as seen by the
    /// first <see cref="FSM{TState,TStateEnum}.StartNewState"/> call.
    /// </summary>
    internal sealed class DerivedFSM : FSM<FakeState, TestStateID>
    {
        private readonly string _label;
        private bool _captured;

        public string LabelSeenOnFirstStart { get; private set; }

        public DerivedFSM(FakeState defaultState, List<FakeState> states, string label)
            : base(defaultState, states)
        {
            _label = label;
        }

        protected override void StartNewState(FakeState newState, TestStateID oldState)
        {
            if (!_captured)
            {
                _captured = true;
                LabelSeenOnFirstStart = _label;
            }

            base.StartNewState(newState, oldState);
        }
    }

    public sealed class FSMTests
    {
        private static TestFSM BuildFsm(out FakeState a, out FakeState b, out FakeState c)
        {
            a = new FakeState(TestStateID.A, TestStateID.B, TestStateID.C);
            b = new FakeState(TestStateID.B, TestStateID.A);
            c = new FakeState(TestStateID.C, TestStateID.A);

            b.CanEnter = false;
            c.CanEnter = false;

            return new TestFSM(a, new List<FakeState> { a, b, c });
        }

        [Test]
        public void Constructor_DoesNotStartAnyState()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out _, out _);

            Assert.IsFalse(fsm.IsInitialized);
            Assert.IsNull(fsm.ActiveState);
            Assert.AreEqual(0, a.StartCount);
        }

        [Test]
        public void Initialize_StartsDefaultState()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out _, out _);

            fsm.Initialize();

            Assert.IsTrue(fsm.IsInitialized);
            Assert.AreSame(a, fsm.ActiveState);
            Assert.AreEqual(1, a.StartCount);
        }

        [Test]
        public void Initialize_IsIdempotent()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out _, out _);

            fsm.Initialize();
            fsm.Initialize();

            Assert.AreEqual(1, a.StartCount);
        }

        /// <summary>Defect 3: the constructor used to call the virtual StartNewState.</summary>
        [Test]
        public void DerivedConstructorFields_AreInitialized_BeforeFirstStartNewState()
        {
            FakeState a = new FakeState(TestStateID.A, TestStateID.B);
            FakeState b = new FakeState(TestStateID.B) { CanEnter = false };

            DerivedFSM fsm = new DerivedFSM(a, new List<FakeState> { a, b }, "constructed");
            fsm.Initialize();

            Assert.AreEqual("constructed", fsm.LabelSeenOnFirstStart);
        }

        /// <summary>Defect 1: this used to throw every frame in the Editor.</summary>
        [Test]
        public void ManualLateUpdate_DoesNotThrow_WhenExitableButNoTargetAcceptsEntry()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out _, out _);
            fsm.Initialize();

            a.CanExit = true;

            Assert.DoesNotThrow(() => fsm.ManualLateUpdate());
            Assert.AreSame(a, fsm.ActiveState);
        }

        [Test]
        public void ManualLateUpdate_DoesNotThrow_WhenStateHasNoTransitionsAtAll()
        {
            FakeState only = new FakeState(TestStateID.A) { CanExit = true };
            TestFSM fsm = new TestFSM(only, new List<FakeState> { only });
            fsm.Initialize();

            Assert.DoesNotThrow(() => fsm.ManualLateUpdate());
            Assert.AreSame(only, fsm.ActiveState);
        }

        [Test]
        public void ManualLateUpdate_TransitionsToPendingState()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out FakeState b, out _);
            fsm.Initialize();

            b.RaiseRequestEnter();
            a.CanExit = true;
            fsm.ManualLateUpdate();

            Assert.AreSame(b, fsm.ActiveState);
            Assert.AreEqual(1, a.EndCount);
            Assert.AreEqual(1, b.StartCount);
            Assert.AreEqual(TestStateID.A, b.LastPreviousState);
        }

        [Test]
        public void ManualLateUpdate_DoesNothing_WhileStateRefusesToExit()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out FakeState b, out _);
            fsm.Initialize();

            b.RaiseRequestEnter();
            fsm.ManualLateUpdate();

            Assert.AreSame(a, fsm.ActiveState);
        }

        /// <summary>Defect 1, other half: an explicit request that nothing satisfies must log, not throw.</summary>
        [Test]
        public void ExplicitExitRequest_WithNoTargetAcceptingEntry_LogsErrorInsteadOfThrowing()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out _, out _);
            fsm.Initialize();

            LogAssert.Expect(LogType.Error, new Regex("requested an exit"));

            Assert.DoesNotThrow(() => a.RaiseRequestExit());
            Assert.AreSame(a, fsm.ActiveState);
        }

        [Test]
        public void ExplicitExitRequest_TransitionsToFirstAcceptingTarget()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out _, out FakeState c);
            fsm.Initialize();

            c.CanEnter = true;
            a.RaiseRequestExit();
            fsm.ManualLateUpdate();

            Assert.AreSame(c, fsm.ActiveState);
        }

        /// <summary>Defect 4: an unauthored transition used to throw out of the event handler.</summary>
        [Test]
        public void RequestEnter_OnUnauthorisedTransition_LogsErrorInsteadOfThrowing()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out FakeState b, out _);
            fsm.Initialize();

            a.DenyTransitionChecks = true;

            LogAssert.Expect(LogType.Error, new Regex("isn't part of the possible transitions"));

            Assert.DoesNotThrow(() => b.RaiseRequestEnter());

            a.CanExit = true;
            fsm.ManualLateUpdate();
            Assert.AreSame(a, fsm.ActiveState);
        }

        /// <summary>Defect 2: the removed state stayed subscribed to the active state.</summary>
        [Test]
        public void UnregisterState_UnsubscribesTheRemovedState()
        {
            TestFSM fsm = BuildFsm(out _, out FakeState b, out _);
            fsm.Initialize();

            Assert.IsTrue(b.HasEnterSubscribers);

            Assert.IsTrue(fsm.UnregisterState(TestStateID.B));
            Assert.IsFalse(b.HasEnterSubscribers);
        }

        /// <summary>Defect 2: StopCurrentState used to hit KeyNotFound on the removed state.</summary>
        [Test]
        public void TransitionAfterUnregisteringAnotherTarget_DoesNotThrow()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out _, out FakeState c);
            fsm.Initialize();

            fsm.UnregisterState(TestStateID.B);

            c.CanEnter = true;
            a.CanExit = true;

            Assert.DoesNotThrow(() => fsm.ManualLateUpdate());
            Assert.AreSame(c, fsm.ActiveState);
        }

        [Test]
        public void UnregisterState_RefusesTheActiveState()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out _, out _);
            fsm.Initialize();

            LogAssert.Expect(LogType.Error, new Regex("can't be unregistered while it is the active state"));

            Assert.IsFalse(fsm.UnregisterState(TestStateID.A));
            Assert.AreSame(a, fsm.ActiveState);
        }

        [Test]
        public void RegisterNewState_RejectsDuplicateWithoutThrowing()
        {
            TestFSM fsm = BuildFsm(out _, out _, out _);

            LogAssert.Expect(LogType.Error, new Regex("is already registered"));

            Assert.IsFalse(fsm.RegisterNewState(new FakeState(TestStateID.B)));
        }

        /// <summary>Defect 5: both of these used to throw once the FSM had been disposed.</summary>
        [Test]
        public void UpdateAfterDispose_DoesNotThrow()
        {
            TestFSM fsm = BuildFsm(out _, out _, out _);
            fsm.Initialize();

            fsm.Dispose();

            Assert.DoesNotThrow(() => fsm.ManualUpdate());
            Assert.DoesNotThrow(() => fsm.ManualLateUpdate());
        }

        [Test]
        public void Dispose_IsIdempotent()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out _, out _);
            fsm.Initialize();

            fsm.Dispose();
            Assert.DoesNotThrow(() => fsm.Dispose());
            Assert.AreEqual(1, a.DisposeCount);
        }

        [Test]
        public void Dispose_EndsActiveStateAndDisposesEveryState()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out FakeState b, out FakeState c);
            fsm.Initialize();

            fsm.Dispose();

            Assert.AreEqual(1, a.EndCount);
            Assert.AreEqual(1, a.DisposeCount);
            Assert.AreEqual(1, b.DisposeCount);
            Assert.AreEqual(1, c.DisposeCount);
            Assert.IsNull(fsm.ActiveState);
        }

        [Test]
        public void ManualUpdate_TicksOnlyTheActiveState()
        {
            TestFSM fsm = BuildFsm(out FakeState a, out FakeState b, out _);
            fsm.Initialize();

            fsm.ManualUpdate();
            fsm.ManualUpdate();

            Assert.AreEqual(2, a.UpdateCount);
            Assert.AreEqual(0, b.UpdateCount);
        }

        [Test]
        public void Constructor_LogsError_WhenDefaultStateIsNotPartOfTheStates()
        {
            FakeState a = new FakeState(TestStateID.A);
            FakeState stranger = new FakeState(TestStateID.B);

            LogAssert.Expect(LogType.Error, new Regex("isn't part of the states"));

            TestFSM fsm = new TestFSM(stranger, new List<FakeState> { a });

            LogAssert.Expect(LogType.Error, new Regex("no valid default state"));
            fsm.Initialize();

            Assert.IsNull(fsm.ActiveState);
        }
    }
}
