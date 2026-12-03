# Drystack-Calculator
Drystack brick facade calculator with UIElements

Pre-requisites -

-> Knowledge of working with UIElements, this project uses this for efficiency instead of regular Canvas system.
-> Knowledge of working with precision based transform arrangements and large scale rendering optimization, this project's core relies heavily on accurately placed bricks on orthographic planes, in large quantities.
-> Knowledge of old and new Input system, to understand the current logic behind screen-to-pointer transformations for primary brick wall user interactions.

Steps to use the source code:

-> As of this Readme commit, the project must be opened with atleast Unity 6000.2.12f1 (Or higher) targeting Windows standalone.
-> The primary scene of the software is in "Assets/ShaderRevamp/Scenes/Main_ShaderRevamp.scene", and the splash screen scene is in "Assets/ShaderRevamp/Scenes/ApplicationEntry.unity"
-> The software currently has the capability to set its global user interface language (Localization) to either English or Dutch. To change the language - Inside the Main scene in editor, in the hierarchy, click on "Common/Localization" gameObject and in the Inspector, for the "Localization Data" field, either select "LocalizationDutch" or "LocalizationEnglish". Both are scriptable objects.
-> Please maintain the namespace separation of all scripts or assets you modify or add to the project, to keep things organized and efficient for the editor.

Documentation attached to this repo:

-> Detailed technical requirement document from initial scope of work.
-> All point-wise documents showing complete working functionality of the project, along with an API documentation.