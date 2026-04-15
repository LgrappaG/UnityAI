namespace MechanicsAssistant.GOAP
{
    /// <summary>
    /// Defines workflow goal conditions.
    /// </summary>
    public class GoalState
    {
        public bool CodeGenerated { get; set; }
        public bool CodeValidated { get; set; }
        public bool CodeOptimized { get; set; }
        public bool CodeAttached { get; set; }

        /// <summary>Check if all goal conditions are satisfied.</summary>
        public bool IsSatisfied() =>
            CodeGenerated && CodeValidated && CodeAttached;
    }
}
