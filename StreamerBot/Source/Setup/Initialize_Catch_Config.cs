// Extracted from Streamer.bot 1.1.5 action: CatchGame - Initialize Catch Config
// Action ID: 7d11e64e-ce61-4852-b985-93c2b0e96156
// Sub-action index: 0
// This is the decoded embedded C# source; runtime behavior is unchanged by extraction.

using System;
using System.IO;
using System.Globalization;
using Newtonsoft.Json.Linq;

public class CPHInline
{
    public bool Execute()
    {
        try
        {
            string dataFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "TwitchCatchGame", "Data"
            );
            string path = Path.Combine(dataFolder, "config.json");
            if (!File.Exists(path))
            {
                CPH.LogInfo("Catch config setup failed: config.json was not found. Run CatchGame - Setup Player Data first.");
                return false;
            }

            JObject root = JObject.Parse(File.ReadAllText(path));
            JObject defaults = CreateDefaults();
            JObject settings = root["catchCommand"] as JObject;
            bool changed = false;
            if (settings == null)
            {
                root["catchCommand"] = defaults;
                changed = true;
            }
            else
            {
                changed = UpdatePreviousBuiltInRates(settings);
                changed |= MigrateMutationBonusesToCatcher(settings);
                changed |= MergeMissing(settings, defaults);
                changed |= MigrateMutationBonusesToCatcher(settings);
            }

            if (changed)
            {
                File.Copy(path, path + ".bak", true);
                File.WriteAllText(path, root.ToString());
                CPH.LogInfo("Catch config initialized. Existing config settings were preserved; only missing catchCommand defaults were added.");
            }
            else
            {
                CPH.LogInfo("Catch config already contains all default keys. No config values were changed.");
            }
            return true;
        }
        catch (Exception ex)
        {
            CPH.LogInfo("Catch config setup error: " + ex.Message);
            return false;
        }
    }

    private JObject CreateDefaults()
    {
        JObject chances = new JObject
        {
            ["Golden"] = 15.0,
            ["Frozen"] = 8.0,
            ["Void"] = 5.0,
            ["Rainbow"] = 3.0,
            ["Celestial"] = 1.5,
            ["Corrupted"] = 1.0,
            ["Just_"] = 0.05
        };
        JObject targetTraits = new JObject();
        JObject catcherTraits = new JObject
        {
            ["Prismatic"] = new JObject { ["Rainbow"] = 2.0 },
            ["Golden Soul"] = new JObject { ["Golden"] = 3.0 },
            ["Voidborn"] = new JObject { ["Void"] = 3.0 },
            ["Celestial Bloodline"] = new JObject { ["Celestial"] = 2.0 },
            ["Critical"] = new JObject { ["Just_"] = 100.0 }
        };
        return new JObject
        {
            ["mutationChancePercent"] = chances,
            ["traitMutationMultipliers"] = targetTraits,
            ["catcherTraitMutationMultipliers"] = catcherTraits,
            ["announceFailedCatches"] = false,
            ["deleteCatchCommandMessages"] = false,
            ["notes"] = "Mutation chances are percentages. Prismatic/Rainbow x2, Golden Soul/Golden x3, Voidborn/Void x3, and Celestial Bloodline/Celestial x2 are catcher-side: the trait holder receives the bonus when catching someone else. Critical is catcher-side and sets Just_ to exactly 5% (100x its 0.05% base chance). Just_ is exempt from mutation-level luck increases. Mutation rolls are independent and can stack."
        };
    }

    private bool MigrateMutationBonusesToCatcher(JObject settings)
    {
        if (settings == null) return false;
        bool changed = false;
        JObject target = settings["traitMutationMultipliers"] as JObject;
        if (target == null) { target = new JObject(); settings["traitMutationMultipliers"] = target; changed = true; }
        JObject catcher = settings["catcherTraitMutationMultipliers"] as JObject;
        if (catcher == null) { catcher = new JObject(); settings["catcherTraitMutationMultipliers"] = catcher; changed = true; }
        string[] names = new string[] { "Prismatic", "Golden Soul", "Voidborn", "Celestial Bloodline" };
        string[] mutations = new string[] { "Rainbow", "Golden", "Void", "Celestial" };
        double[] defaults = new double[] { 2.0, 3.0, 3.0, 2.0 };
        for (int i = 0; i < names.Length; i++)
        {
            JObject oldTrait = target[names[i]] as JObject;
            JObject newTrait = catcher[names[i]] as JObject;
            if (newTrait == null) { newTrait = new JObject(); catcher[names[i]] = newTrait; changed = true; }
            if (oldTrait != null)
            {
                foreach (JProperty legacyProperty in oldTrait.Properties())
                {
                    if (newTrait[legacyProperty.Name] == null)
                    { newTrait[legacyProperty.Name] = legacyProperty.Value.DeepClone(); changed = true; }
                }
            }
            string mutation = mutations[i];
            if (newTrait[mutation] == null) { newTrait[mutation] = defaults[i]; changed = true; }
            if (target[names[i]] != null) { target.Remove(names[i]); changed = true; }
        }
        JObject oldCritical = target["Critical"] as JObject;
        JObject oldUntouchable = target["Untouchable"] as JObject;
        JObject oldUnobtainable = target["Unobtainable"] as JObject;
        if (oldCritical == null || oldCritical["Just_"] == null)
            oldCritical = oldUntouchable != null && oldUntouchable["Just_"] != null ? oldUntouchable : oldUnobtainable;
        JObject critical = catcher["Critical"] as JObject;
        if (critical == null) { critical = new JObject(); catcher["Critical"] = critical; changed = true; }
        if (critical["Just_"] == null && oldCritical != null && oldCritical["Just_"] != null)
        { critical["Just_"] = oldCritical["Just_"].DeepClone(); changed = true; }
        if (critical["Just_"] == null) { critical["Just_"] = 100.0; changed = true; }
        if (target["Critical"] != null) { target.Remove("Critical"); changed = true; }
        if (target["Untouchable"] != null) { target.Remove("Untouchable"); changed = true; }
        if (target["Unobtainable"] != null) { target.Remove("Unobtainable"); changed = true; }
        return changed;
    }

    private bool UpdatePreviousBuiltInRates(JObject settings)
    {
        JObject chances = settings["mutationChancePercent"] as JObject;
        if (chances == null) return false;
        bool changed = false;
        string[] names = new string[] { "Golden", "Frozen", "Void", "Rainbow", "Celestial", "Corrupted" };
        double[] oldValues = new double[] { 1.0, 0.4, 0.2, 0.1, 0.02, 0.01 };
        double[] newValues = new double[] { 15.0, 8.0, 5.0, 3.0, 1.5, 1.0 };
        for (int i = 0; i < names.Length; i++)
        {
            JToken token = chances[names[i]];
            double current;
            if (token != null && double.TryParse(token.ToString(), NumberStyles.Any, CultureInfo.InvariantCulture, out current) &&
                Math.Abs(current - oldValues[i]) < 0.0000001)
            {
                chances[names[i]] = newValues[i];
                changed = true;
            }
        }
        return changed;
    }

    private bool MergeMissing(JObject target, JObject defaults)
    {
        bool changed = false;
        foreach (JProperty property in defaults.Properties())
        {
            JToken existing = target[property.Name];
            JObject existingObject = existing as JObject;
            JObject defaultObject = property.Value as JObject;
            if (existing == null)
            {
                target[property.Name] = property.Value.DeepClone();
                changed = true;
            }
            else if (existingObject != null && defaultObject != null)
            {
                changed |= MergeMissing(existingObject, defaultObject);
            }
        }
        return changed;
    }
}
