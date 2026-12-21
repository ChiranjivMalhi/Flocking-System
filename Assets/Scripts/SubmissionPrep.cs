// ============================================================================
// SUBMISSION-PREP: a Unity Editor Tool for The Easy Packaging of PCG Projects.
//   - VERSION: 1.0.0
//   [Brought to you by the PCG TA Team! o(*^▽^*)o]
// ============================================================================
// INSTALLATION (for TAs / students):
//   1. Create a folder named "Editor" anywhere inside your project's Assets
//      folder if one does not already exist (e.g. Assets/Editor/).
//   2. Place this file inside that Editor folder.
//   3. Unity will recompile automatically. A new menu will appear:
//      Tools > Prepare Submission...
//
// USAGE:
//   1. Save your scene(s) in Unity (File > Save, or Ctrl/Cmd+S).
//   2. Open Tools > Prepare Submission... from the menu bar.
//   3. Fill in Last Name, First Name, and Project.
//   4. Choose a destination folder (e.g. Desktop) where the cleaned copy
//      and final ZIP should be created.
//   5. Click "Prepare Submission". The tool will:
//        - Copy the project into <LastName>_<FirstName>_<Project>/,
//          skipping Library, Temp, Obj/obj, .git, .vs, .vscode, logs,
//          UserSettings, .csproj/.sln files, and other IDE/build junk.
//        - Verify readme.txt/readme.md
//        - Duplicate readme such that it is in the project root and Assets/
//        - Zip the folder to <LastName>_<FirstName>_<Project>.zip.
//        - Report the final size and flag it if it looks unusually large
//          (which usually means something that should have been excluded
//          leaked through).
//
// NOTE: This tool only ever reads from your live project and writes to a
// brand-new copy elsewhere on disk. It never deletes or modifies anything
// in your open project, so there is no need to close Unity first.
// ============================================================================
// If you run into any technical issues or bugs with this tool, please let 
//   your TAs know!~~so we can get them fixed! :D
// ============================================================================

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class SubmissionPrepWindow : EditorWindow
{
	private enum Project {
		Unspecified, Warmup1, Warmup2, Project1, Project2, Project3, Project4
	}


    private string lastName = "";
    private string firstName = "";
	private Project project = Project.Unspecified;
    private string destinationParentFolder = "";
    private bool keepUnzippedFolder = false;

	private float timeTilRecheckReadme = 0;

	// `readmesFound`: valid when it has exactly one entry
	// *  0 entries -> [WARNING]: no readme (user must create one!)
	// *  1 entry   -> valid :D
	// * >1 entries -> [WARNING]: too many readmes (can not determine which one is correct)
	private List<string> readmesFound = new List<string>();
	private bool onlyReadmeIsMarkdown = false;
	
	private static float MAX_TIME_TIL_RECHECK_README = 5.0f;

    // Directory names (anywhere in the tree, case-insensitive) that should
    // never be copied into the submission.
    private static readonly HashSet<string> ExcludedDirNames = new HashSet<string>(
        StringComparer.OrdinalIgnoreCase)
    {
        "Library",
        "Temp",
        "Obj",
        "obj",
        ".git",
        ".vs",
        ".vscode",
        "Logs",
        "UserSettings",
        "MemoryCaptures",
        "Build",
        "Builds",
        ".idea",
    };

    // File extensions that should never be copied, wherever they appear.
    private static readonly HashSet<string> ExcludedFileExtensions = new HashSet<string>(
        StringComparer.OrdinalIgnoreCase)
    {
        ".csproj",
        ".sln",
        ".slnx",
        ".user",
        ".userprefs",
        ".suo",
        ".DS_Store".ToLowerInvariant(), // handled specially below too
    };

    // Specific filenames (not extensions) to skip.
    private static readonly HashSet<string> ExcludedFileNames = new HashSet<string>(
        StringComparer.OrdinalIgnoreCase)
    {
        ".DS_Store",
        "Thumbs.db",
        "desktop.ini",
    };

    // Root-level entries we actually want to keep. Anything else at the
    // project root that isn't explicitly excluded above will still be
    // copied (e.g. a README the student already made), but we call these
    // out so the report makes it obvious what mattered.
    private static readonly string[] ExpectedRootFolders =
    {
        "Assets",
        "ProjectSettings",
        "Packages",
    };

    private const long SizeWarningThresholdBytes = 10L * 1024 * 1024; // 200 MB

    [MenuItem("Tools/Prepare Submission...")]
    public static void ShowWindow()
    {
        var window = GetWindow<SubmissionPrepWindow>(true, "Prepare Submission", true);
        window.minSize = new Vector2(420, 260);
    }

	private void CheckReadme()
	{
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string assetsDir = Path.Combine(projectRoot, "Assets");

		readmesFound.Clear();

		void AddIfExistent(string path) {
			if (File.Exists(path)) {
				readmesFound.Add(path);
			}
		}

		AddIfExistent(Path.Combine(projectRoot, "README.txt"));
		AddIfExistent(Path.Combine(projectRoot, "README.md"));
		AddIfExistent(Path.Combine(assetsDir,   "README.txt"));
		AddIfExistent(Path.Combine(assetsDir,   "README.md"));

		onlyReadmeIsMarkdown = readmesFound.Count == 1 && readmesFound[0].EndsWith(".md");
	}

	private void Update() {
		if (timeTilRecheckReadme <= 0) {
			timeTilRecheckReadme = MAX_TIME_TIL_RECHECK_README;

			CheckReadme();
		} else {
			timeTilRecheckReadme -= Time.deltaTime;
		}
	}

	private string TooManyReadmesWarningMsg() {
		return "[WARNING]:"
			+ "\nToo many READMEs detected."
			+ "\n---"
			+ $"\nFOUND:"
			+ $"\n{string.Join("\n", readmesFound)}"
			+ "\n---"
			+ "\nPlease provide only one README, so that your graders don't wind up reading the wrong document.";
	}

	private string NoReadmeWarningMsg() {
		return "[WARNING]:"
				+ "\nNo README.txt or README.md found."
				+ "\n---"
				+ "\nPlease create one that briefly describes your project, applicable controls, and anything your grader(s) need to do to see the full effect of your work; if you went beyond the project requirements: this is a good place to mention such, so that your hard work is not missed."
				+ "\n---"
				+ "\nThis file should be placed in the Assets/ folder or in project's root.";
	}

	private void OnGUI()
	{
		EditorGUILayout.Space(8);
		EditorGUILayout.LabelField("Submission Info", EditorStyles.boldLabel);

		lastName = EditorGUILayout.TextField("Last Name", lastName);
		firstName = EditorGUILayout.TextField("First Name", firstName);
		project = (Project) EditorGUILayout.EnumPopup("Project", (Enum) project);

		EditorGUILayout.Space(10);
		EditorGUILayout.LabelField("Destination", EditorStyles.boldLabel);
		EditorGUILayout.BeginHorizontal();
		EditorGUILayout.TextField(
				string.IsNullOrEmpty(destinationParentFolder)
				? "(choose a folder, e.g. Desktop)"
				: destinationParentFolder);
		if (GUILayout.Button("Browse...", GUILayout.Width(80)))
		{
			string chosen = EditorUtility.OpenFolderPanel(
					"Choose where to create the submission", "", "");
			if (!string.IsNullOrEmpty(chosen))
			{
				string rejectionReason = ValidateDestinationCandidate(chosen);
				if (rejectionReason != null)
				{
					EditorUtility.DisplayDialog(
							"Invalid Destination",
							rejectionReason,
							"OK");
				}
				else
				{
					destinationParentFolder = chosen;
				}
			}
		}
		EditorGUILayout.EndHorizontal();

		EditorGUILayout.Space(10);
		keepUnzippedFolder = EditorGUILayout.ToggleLeft("Keep the unzipped, output folder for testing? ", keepUnzippedFolder);
		EditorGUILayout.Space(16);

		string submissionName = BuildSubmissionName();
		if (!string.IsNullOrEmpty(submissionName))
		{
			EditorGUILayout.HelpBox(
					$"Will create:"
					+ (keepUnzippedFolder ? $"\n{submissionName}/" : "")
					+ $"\n{submissionName}.zip",
					MessageType.Info);
		}

		if (readmesFound.Count == 0) {
			EditorGUILayout.HelpBox(
					NoReadmeWarningMsg(),
					MessageType.Warning);
		} else if (readmesFound.Count == 1) {
			EditorGUILayout.HelpBox(
					$"[README FOUND]:"
					+ $"\n@ {readmesFound[0]}"
					+ "\n---"
					+ "\nThis README should briefly describe your project, applicable controls, and anything your grader(s) need to do to see the full effect of your work; if you went beyond the project requirements: this is a good place to mention such, so that your hard work is not missed.",
					MessageType.Info);
		} else {
			EditorGUILayout.HelpBox(
					TooManyReadmesWarningMsg(),
					MessageType.Warning);
		}

		EditorGUILayout.Space(8);
		GUI.enabled = IsSubmissionReady();
		if (GUILayout.Button("Prepare Submission", GUILayout.Height(32)))
		{
			RunSubmissionPrep();
		}
		GUI.enabled = true;

		if (!IsSubmissionReady())
		{
			string neededInputActions = "";
			if (!AreInputsReady()) {
				neededInputActions = "\n* Fill in ";

				List<string> inputNecessities = new List<string>();

				if (string.IsNullOrWhiteSpace(lastName)) { inputNecessities.Add("last name"); }
				if (string.IsNullOrWhiteSpace(firstName)) { inputNecessities.Add("first name"); }
				if (project == Project.Unspecified) { inputNecessities.Add("project"); }
				if (string.IsNullOrWhiteSpace(destinationParentFolder) || Directory.Exists(destinationParentFolder)) { inputNecessities.Add("destination folder"); }

				for (int i = 0; i < inputNecessities.Count; i++) {
					if (i == inputNecessities.Count - 1 && inputNecessities.Count > 1) {
						neededInputActions += ((inputNecessities.Count > 2) ? ", " : " ") + "and "; 
					}
					else if (i > 0 && inputNecessities.Count > 2) {
						neededInputActions += ", "; 
					}
					neededInputActions += inputNecessities[i];
				}
			}

			string neededReadmeActions = "";
			if (readmesFound.Count == 0) {
				neededReadmeActions = "\n* Create a valid README.txt or README.md";
			} else if (readmesFound.Count > 1) {
				neededReadmeActions = "\n* Provide only 1 README.txt or README.md";
			}

			string neededActions = "To Continue:"
				+ neededInputActions
				+ neededReadmeActions;

			EditorGUILayout.HelpBox(
					neededActions,
					MessageType.None);
		}
	}

    // Returns null if the candidate destination folder is safe to use.
    // Otherwise returns a human-readable reason it was rejected.
    // Blocks only: the live project's own root, and any folder inside the
    // live project (Assets, ProjectSettings, a stray Library folder, etc.).
    private string ValidateDestinationCandidate(string candidate)
    {
        string projectRoot = Path.GetFullPath(Directory.GetParent(Application.dataPath).FullName)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string candidateFull = Path.GetFullPath(candidate)
            .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
 
        bool IsSamePath(string a, string b) =>
            string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
 
        bool IsAncestorOf(string possibleAncestor, string possibleDescendant) =>
            possibleDescendant.StartsWith(
                possibleAncestor + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase);
 
        if (IsSamePath(candidateFull, projectRoot))
        {
            return "You picked the project folder itself. Choose a different location " +
                   "(e.g. your Desktop, or a shared \"Class Projects\" folder) so the copy " +
                   "isn't created inside your live project.";
        }
 
        if (IsAncestorOf(projectRoot, candidateFull))
        {
            return "That folder is inside your Unity project. Copying into it would place " +
                   "the submission inside the live project (and Unity may try to import the " +
                   "loose files as assets). Choose a location outside the project — e.g. your " +
                   "Desktop, or a folder that has the project as a sibling, not a parent.";
        }
 
        return null;
    }

	private bool AreInputsReady() {
        return !string.IsNullOrWhiteSpace(lastName)
            && !string.IsNullOrWhiteSpace(firstName)
            && project != Project.Unspecified
            && !string.IsNullOrWhiteSpace(destinationParentFolder)
            && Directory.Exists(destinationParentFolder);
	}

    private bool IsSubmissionReady()
    {
		return AreInputsReady()
			&& readmesFound.Count == 1;
    }

    private string BuildSubmissionName()
    {
        if (string.IsNullOrWhiteSpace(lastName)
            || string.IsNullOrWhiteSpace(firstName)
            || project == Project.Unspecified)
        {
            return "";
        }

        string Sanitize(string s) =>
            new string(s.Where(c => !Path.GetInvalidFileNameChars().Contains(c)).ToArray()).Trim();

        return $"{Sanitize(lastName)}_{Sanitize(firstName)}_{Sanitize(Enum.GetName(typeof (Project), project))}";
    }

    private void RunSubmissionPrep()
    {
		CheckReadme(); // check immediately before, since the last check may be out-dated if they quickly changed their readme structure!

		// bool proceedWithoutReadmeCopying = false;
		if (readmesFound.Count != 1) {
            EditorUtility.DisplayDialog(
				"README ERROR",
				(readmesFound.Count == 0) ? NoReadmeWarningMsg() : TooManyReadmesWarningMsg(),
                "OK");
			return;
		}

        string submissionName = BuildSubmissionName();
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        string destinationFolder = Path.Combine(destinationParentFolder, submissionName);
        string zipPath = Path.Combine(destinationParentFolder, submissionName + ".zip");

		string latestStageReached = "Pre-anything"; // used for error reporting which stage failed

		void MarkProgressStage(string newStage, float approxProportionDone) {
			latestStageReached = newStage;
            EditorUtility.DisplayProgressBar("Preparing Submission", newStage, approxProportionDone);
		}

        try
        {
			bool dirAlreadyExists = Directory.Exists(destinationFolder);
			bool zipAlreadyExists = File.Exists(zipPath);
			if (dirAlreadyExists || zipAlreadyExists)
			{
				bool bothExist = dirAlreadyExists && zipAlreadyExists;
				string folderAndOrZip =
					$"{(dirAlreadyExists ? "Folder" : "")}{(bothExist ? " and " : "")}{(zipAlreadyExists ? "Zip" : "")}";
				string itOrThem = bothExist ? "them" : "it";

				MarkProgressStage($"Overwrite existing {folderAndOrZip.ToLower()}", 0.0f);
				bool overwrite = EditorUtility.DisplayDialog(
					$"Output {folderAndOrZip} Already Exist{(bothExist ? "" : "s")}",
					(dirAlreadyExists ? $"The output folder \"{submissionName}\" already exists at the destination.\n" : "") +
					(zipAlreadyExists ? $"The output zip \"{submissionName}.zip\" already exists at the destination.\n" : "") +
					$"\nOverwrite {itOrThem}?",
					"Overwrite",
					"Cancel");

				if (!overwrite)
				{
					EditorUtility.ClearProgressBar();
					return;
				}

				if (dirAlreadyExists) {
					Directory.Delete(destinationFolder, true);
				}

				if (zipAlreadyExists)
				{
					File.Delete(zipPath);
				}
			}

			var stats = new CopyStats();

			MarkProgressStage("Copying project files...", 0.0f);
            Directory.CreateDirectory(destinationFolder);
            CopyDirectoryRecursive(projectRoot, destinationFolder, stats, isRoot: true);

			MarkProgressStage("Duplicating README across useful locations for graders...", 0.7f);
			{ // copy readme across locations
				string readmeExt = onlyReadmeIsMarkdown ? "md" : "txt";

				string outputProjectRoot = destinationFolder;
				string outputAssetsDir = Path.Combine(outputProjectRoot, "Assets");

				string existingReadmePath = readmesFound[0];
				void CopyReadmeToLocationIfNotThere(string path) {
					if (!File.Exists(path)) {
						File.Copy(existingReadmePath, path);
					}
				}

				CopyReadmeToLocationIfNotThere(Path.Combine(outputProjectRoot, $"README.{readmeExt}"));
				CopyReadmeToLocationIfNotThere(Path.Combine(outputAssetsDir,   $"README.{readmeExt}"));
			}

            MarkProgressStage("Creating ZIP archive...", 0.85f);
            ZipFile.CreateFromDirectory(
                destinationFolder,
                zipPath,
                System.IO.Compression.CompressionLevel.Optimal,
                includeBaseDirectory: true);
            
            if (!keepUnzippedFolder)
            {
				MarkProgressStage("Deleting intermediate folder...", 0.95f);
                Directory.Delete(destinationFolder, true);
            }

            EditorUtility.ClearProgressBar();

            long zipSizeBytes = new FileInfo(zipPath).Length;
            ReportResults(submissionName, destinationFolder, zipPath, zipSizeBytes, stats);
        }
        catch (Exception e)
        {
            EditorUtility.ClearProgressBar();

            Debug.LogException(e);

            bool viewManualZipInstructions = !EditorUtility.DisplayDialog(
                $"Error\n(Stage: {latestStageReached})",
                "Something went wrong while preparing the submission:\n\n"
				+ e.Message
				+ "\n\n---\nIf you need help resolving this: please reach out to your TAs!"
				+ "\n\nIf problems persist and the deadline is near, please follow the manual submission creation instructions.",
                "OK",
				"View Manual Submission Creation Instructions");

			if (viewManualZipInstructions) {
				Debug.Log("# Manual Submission Creation Instructions..."
						+ "\n\nIn order to make the zip file that you turn in to Canvas a manageable size, please follow the directions below carefully:"
						+ "\n\nDetermine where Unity stores your projects, and then find the directory that contains your warm-up project folder. Make a COPY of this entire project folder. Go into the Library sub-folder of this copy of your project folder and DELETE the following files and/or folders, if they are present:"
						+ "\n\nFolders to delete (from Library): Artifacts, Bee, BurstCache, PackageCache, ScriptAssemblies, Search, ShaderCache"
						+ "\n\nFiles to delete (from Library): ArtifactDB, SourceAssetDB"
						+ "\n\nZip up this (now much smaller) copy of the project folder and submit this zipped file to Canvas. If your zip file is larger than 10 MB, you probably did not delete all of the files and folders listed above from the Library sub-folder."
						+ "\n\n(Please also try unzipping & running this: and checking that your project still works as intended.)"
						+ "\n---");

				EditorUtility.DisplayDialog("Manual Submission Creation Instructions",
						"Select \"# Manual Submission Creation Instructions...\" in the Editor's Console to read full instructions"
						+ "\n\nNOTE: the log instructions might appear only after you press OK below.",
						"OK");
			}
        }
    }

    private class CopyStats
    {
        public int FilesCopied;
        public long BytesCopied;
        public List<string> SkippedDirs = new List<string>();
        public List<string> TopLevelIncluded = new List<string>();
    }

    private void CopyDirectoryRecursive(string sourceDir, string destDir, CopyStats stats, bool isRoot)
    {
        var dirInfo = new DirectoryInfo(sourceDir);

        foreach (DirectoryInfo subDir in dirInfo.GetDirectories())
        {
            if (ExcludedDirNames.Contains(subDir.Name))
            {
                stats.SkippedDirs.Add(GetRelativeDisplayPath(subDir.FullName));
                continue;
            }

            if (string.Equals(
                    Path.GetFullPath(subDir.FullName).TrimEnd(Path.DirectorySeparatorChar),
                    Path.GetFullPath(destDir).TrimEnd(Path.DirectorySeparatorChar),
                    StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string newDestDir = Path.Combine(destDir, subDir.Name);
            Directory.CreateDirectory(newDestDir);

            if (isRoot)
            {
                stats.TopLevelIncluded.Add(subDir.Name);
            }

            CopyDirectoryRecursive(subDir.FullName, newDestDir, stats, isRoot: false);
        }

        foreach (FileInfo file in dirInfo.GetFiles())
        {
            if (ExcludedFileNames.Contains(file.Name))
            {
                continue;
            }
            if (ExcludedFileExtensions.Contains(file.Extension))
            {
                continue;
            }

            string destFilePath = Path.Combine(destDir, file.Name);
            file.CopyTo(destFilePath, overwrite: true);
            stats.FilesCopied++;
            stats.BytesCopied += file.Length;
        }
    }

    private string GetRelativeDisplayPath(string fullPath)
    {
        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        if (fullPath.StartsWith(projectRoot, StringComparison.OrdinalIgnoreCase))
        {
            return fullPath.Substring(projectRoot.Length).TrimStart(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        }
        return fullPath;
    }

	private string SizeStr(long bytes) {
		if (bytes >= (1024 * 1024)) {
			return $"{bytes / (1024.0 * 1024.0):F1} MB";
		} else if (bytes >= 1024) {
			return $"{bytes / (1024.0):F1} KB";
		}
		return $"{bytes} bytes";
	}

    private void ReportResults(
        string submissionName,
        string destinationFolder,
        string zipPath,
        long zipSizeBytes,
        CopyStats stats)
    {
        string sizeStr = SizeStr(zipSizeBytes);

        bool oversized = zipSizeBytes > SizeWarningThresholdBytes;

        var missingExpected = ExpectedRootFolders
            .Where(f => !stats.TopLevelIncluded.Contains(f))
            .ToList();

        Debug.Log(
            $"[Submission Prep] Done.\n" +
            $"Folder: {destinationFolder}\n" +
            $"ZIP: {zipPath}\n" +
            $"ZIP size: {sizeStr}\n" +
            $"Files copied: {stats.FilesCopied}\n" +
            $"Top-level folders included: {string.Join(", ", stats.TopLevelIncluded)}\n" +
            $"Skipped: {string.Join(", ", stats.SkippedDirs.Distinct())}");

        string message =
            $"Submission created:\n\n" +
            $"{zipPath}\n\n" +
            $"Size: {sizeStr}\n" +
            $"Files copied: {stats.FilesCopied}\n" +
            $"Included: {string.Join(", ", stats.TopLevelIncluded)}";

        if (missingExpected.Count > 0)
        {
            message += $"\n\nWARNING: expected folder(s) not found: {string.Join(", ", missingExpected)}. " +
                       "Double check this is a valid Unity project root.";
        }

        if (oversized)
        {
            message += $"\n\nWARNING: this ZIP is over " +
                       $"{SizeWarningThresholdBytes / (1024 * 1024)} MB. " +
                       "That's larger than expected for source-only submissions — " +
                       "check for large binary assets or a leftover folder that should have been excluded.";
        }

		bool doneWithWarnings = oversized || missingExpected.Count > 0;
        EditorDialog.DisplayAlertDialog(
            doneWithWarnings ? "Done (with warnings)" : "Done.\nRemember to test the copied project and ensure everything looks as expected before submitting.",
            message,
            "OK",
			doneWithWarnings ? DialogIconType.Warning : DialogIconType.Info);

        EditorUtility.RevealInFinder(zipPath);
    }
}
