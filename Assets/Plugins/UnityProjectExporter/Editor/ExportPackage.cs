#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using WindowsImport.User32;

public class ExportPackage
{
    [MenuItem("Export/Export Backup")]
    static void export()
    {
        // Piece the current date together according to the backup format
        string year = ("" + DateTime.Now.Year).Substring(("" + DateTime.Now.Year).Length - 2, 2);
        string month = (DateTime.Now.Month < 10) ? ("0" + DateTime.Now.Month) : ("" + DateTime.Now.Month);
        string day = (DateTime.Now.Day < 10) ? ("0" + DateTime.Now.Day) : ("" + DateTime.Now.Day);

        string date = year + "-" + month + "-" + day;

        // Piece the current version together by cycling through the version string
        string currentVersion = Application.version;

        string compoundVersion = currentVersion.Split('V')[1];
        string[] versionParts = compoundVersion.Split('.');

        int release = int.Parse(versionParts[0]);
        int mayor = int.Parse(versionParts[1]);
        int minor = int.Parse(versionParts[2]);

        bool doNotChangeVersion = false;

        // Start a dialouge to increment the next version automaticaly
        int dialogue = User32.MessageBox("Incrementeer mineur versie?", "Export Backup", User32.MessageBoxType.YES_NO_CANCEL);

        // If yes
        if (dialogue == 6)
        {
            minor++;
        }
        // If no
        else if (dialogue == 7)
        {
            // Start a dialouge to increment the mayor version
            int dialogue2 = User32.MessageBox("Incrementeer hoofd versie?", "Export Backup", User32.MessageBoxType.YES_NO_CANCEL);
            // If yes
            if (dialogue2 == 6)
            {
                mayor++;
            }
            // If no
            else if (dialogue2 == 7)
            {
                // Start a dialouge to increment the release version
                int dialogue3 = User32.MessageBox("Incrementeer uitgave versie?", "Export Backup", User32.MessageBoxType.YES_NO_CANCEL);
                // If yes
                if (dialogue3 == 6)
                {
                    release++;
                }
                // If no
                else if (dialogue3 == 7)
                {
                    // Start a dialouge to export without increasing the version
                    int dialogue5 = User32.MessageBox("Exporteer zonder versie verschuiving?", "Export Backup", User32.MessageBoxType.OK_CANCEL);
                    if (dialogue5 == 1)
                    {
                        doNotChangeVersion = true;
                    }
                    else
                    {
                        return;
                    }
                }
                // If cancel
                else if (dialogue3 == 2)
                {
                    return;
                }
            }
            // If cancel
            else if (dialogue2 == 2)
            {
                return;
            }
        }
        // If cancel
        if (dialogue == 2)
        {
            return;
        }

        // Merge all factors to get the next Version format
        string nextVersion = date + " V" + release + "." + mayor + "." + minor;

        string log = 
            "Te exporteren versie nummer: " + nextVersion + "\n"
            //+
            //"Nieuw versie nummer: " + nextVersion
            ;

        int cancel = User32.MessageBox(log, "Export Backup", User32.MessageBoxType.OK_CANCEL);
        if (cancel != 1) return;

        AssetDatabase.ExportPackage
            (
                AssetDatabase.GetAllAssetPaths(),
                nextVersion + ".unitypackage",
                    ExportPackageOptions.Interactive |
                    ExportPackageOptions.Recurse |
                    ExportPackageOptions.IncludeDependencies |
                    ExportPackageOptions.IncludeLibraryAssets
            );

        if (!doNotChangeVersion) PlayerSettings.bundleVersion = nextVersion;

        //string log = "Export successvol!\n\n" + "Geëxporteerde versie nummer: " + currentVersion + "\n" + "Nieuw versie nummer: " + nextVersion;

        //byte[] unicodeBytes = Encoding.Unicode.GetBytes(log);
        //byte[] asciiBytes = Encoding.Convert(Encoding.Unicode, Encoding.ASCII, unicodeBytes);

        //char[] asciiCharacters = Encoding.ASCII.GetChars(asciiBytes);
        //string asciiLog = new string(asciiCharacters);

        //User32.MessageBox("Export successvol!\n\n" + "Ge" + Encoding.ASCII.GetChars(new byte[] { 137 })[0] + "xporteerd versie nummer: " + currentVersion + "\n" + "Nieuw versie nummer: " + nextVersion, "Export Backup");
        //User32.MessageBox(asciiLog, "Export Backup");

        //string log =
        //    "Bezig met exporteren...\n\n" +
        //    "Geexporteerde versie nummer: " + currentVersion + "\n" +
        //    "Nieuw versie nummer: " + nextVersion;

        //User32.MessageBox(log, "Export Backup");
    }
}
#endif