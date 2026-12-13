using UnityEditor.Build;
using UnityEditor.Build.Reporting;

public sealed class PersistentIdBuildPreprocessor : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    public void OnPreprocessBuild(BuildReport report)
    {
        PersistentIdMenu.SyncAll();
    }
}
