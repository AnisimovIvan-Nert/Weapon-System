using Nert.Foundation;

namespace Nert.Weapons.Sandbox;

public interface ISandboxActions
{
    void Fire();
    void StartReload();
    void ToggleMod(SubjectId mod);
    void Record();
    void Stop();
    void Replay();
}
