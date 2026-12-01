
using System;

public interface ITelemetrySource
{
    event Action<SpacecraftState> StateReceived;

    void StartSource();

    void StopSource();

    void Tick(float deltaTime);
}
