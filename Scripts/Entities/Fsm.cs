using System;
using System.Collections.Generic;

namespace BabyMonkey;

public sealed class Fsm<TState, TContext> where TState : struct, Enum
{
    private readonly struct StateHandler
    {
        public readonly Action<TContext> OnEnter;
        public readonly Action<TContext, float> OnUpdate;
        public readonly Action<TContext> OnExit;

        public StateHandler(Action<TContext> enter, Action<TContext, float> update, Action<TContext> exit)
        {
            OnEnter = enter;
            OnUpdate = update;
            OnExit = exit;
        }
    }

    private readonly TContext _context;
    private readonly Dictionary<TState, StateHandler> _handlers = new Dictionary<TState, StateHandler>();
    private TState _currentState;
    private bool _hasCurrentState;

    public TState CurrentState => _currentState;

    public Fsm(TContext context)
    {
        _context = context;
    }

    public void RegisterState(TState state, Action<TContext> onEnter = null, Action<TContext, float> onUpdate = null, Action<TContext> onExit = null)
    {
        _handlers[state] = new StateHandler(onEnter, onUpdate, onExit);
    }

    public void TransitionTo(TState nextState)
    {
        if (_hasCurrentState)
        {
            if (_handlers.TryGetValue(_currentState, out StateHandler currHandler))
            {
                currHandler.OnExit?.Invoke(_context);
            }
        }

        _currentState = nextState;
        _hasCurrentState = true;

        if (_handlers.TryGetValue(_currentState, out StateHandler nextHandler))
        {
            nextHandler.OnEnter?.Invoke(_context);
        }
    }

    public void Update(float dt)
    {
        if (_hasCurrentState && _handlers.TryGetValue(_currentState, out StateHandler handler))
        {
            handler.OnUpdate?.Invoke(_context, dt);
        }
    }
}
