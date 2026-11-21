using System;
using System.Collections.Generic;

namespace BabyMonkey;

public enum BtStatus
{
    Success,
    Failure,
    Running
}

public interface IBtNode<TContext>
{
    BtStatus Tick(TContext context);
}

public sealed class BtAction<TContext> : IBtNode<TContext>
{
    private readonly Func<TContext, BtStatus> _action;

    public BtAction(Func<TContext, BtStatus> action)
    {
        _action = action;
    }

    public BtStatus Tick(TContext context)
    {
        return _action != null ? _action(context) : BtStatus.Failure;
    }
}

public sealed class BtCondition<TContext> : IBtNode<TContext>
{
    private readonly Predicate<TContext> _predicate;

    public BtCondition(Predicate<TContext> predicate)
    {
        _predicate = predicate;
    }

    public BtStatus Tick(TContext context)
    {
        return _predicate != null && _predicate(context) ? BtStatus.Success : BtStatus.Failure;
    }
}

public sealed class BtSequence<TContext> : IBtNode<TContext>
{
    private readonly IBtNode<TContext>[] _children;

    public BtSequence(params IBtNode<TContext>[] children)
    {
        _children = children ?? Array.Empty<IBtNode<TContext>>();
    }

    public BtStatus Tick(TContext context)
    {
        for (int i = 0; i < _children.Length; i++)
        {
            BtStatus status = _children[i].Tick(context);
            if (status != BtStatus.Success)
            {
                return status;
            }
        }
        return BtStatus.Success;
    }
}

public sealed class BtSelector<TContext> : IBtNode<TContext>
{
    private readonly IBtNode<TContext>[] _children;

    public BtSelector(params IBtNode<TContext>[] children)
    {
        _children = children ?? Array.Empty<IBtNode<TContext>>();
    }

    public BtStatus Tick(TContext context)
    {
        for (int i = 0; i < _children.Length; i++)
        {
            BtStatus status = _children[i].Tick(context);
            if (status != BtStatus.Failure)
            {
                return status;
            }
        }
        return BtStatus.Failure;
    }
}
