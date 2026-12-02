using System;
using UnityEngine;

namespace CompanyCore
{
    public interface IInputReader
    {
        bool IsInputEnabled { get; }

        Vector2 Move { get; }

        Vector2 Look { get; }

        event Action OnInteract;

        event Action OnJump;

        event Action OnPause;
    }
}