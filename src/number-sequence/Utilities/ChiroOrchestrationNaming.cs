namespace number_sequence.Utilities
{
    /// <summary>
    /// The durable orchestration instance id for a chiro record's pdf generation.
    /// Shared by every place that creates one because the id is deterministic from the row id and would otherwise collide with itself on a retry.
    /// Folding in <see cref="Models.ChiroRecord.ProcessAttempt"/> is what makes a retry's id distinct, the same way <c>Invoice.FriendlyId</c> folds in its own attempt counter.
    /// </summary>
    public static class ChiroOrchestrationNaming
    {
        public static string InstanceId(string rowId, string templateId, int processAttempt) => $"{rowId.MakeHumanFriendly()}_{templateId}_{processAttempt:000}";

        /// <summary>
        /// The reverse of <see cref="InstanceId"/>, for the species.
        /// A chiro <see cref="Models.EmailDocument"/>'s id is its instance id, and nothing else on that row names the species its pdf is delivered under.
        /// The id from before <see cref="Models.ChiroRecord.ProcessAttempt"/> lacks the attempt suffix but has the template id in the same place.
        /// </summary>
        public static ChiroSpeciesDefinition Species(string instanceId)
        {
            string[] parts = instanceId.Split('_');
            return parts.Length >= 2
                ? ChiroSpeciesDefinition.GetByTemplateId(parts[1])
                : throw new ArgumentException($"[{instanceId}] is not a chiro orchestration instance id.", nameof(instanceId));
        }
    }
}
