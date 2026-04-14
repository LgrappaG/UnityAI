using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using MechanicsAssistant.Hooks;

namespace MechanicsAssistant.Examples
{
    /// <summary>
    /// Example hook that demonstrates context injection and modification.
    /// Adds custom context data (component info, GameObject metadata, etc.) to enrich the LLM prompt.
    /// Shows how to implement "context enricher" hooks that improve code generation quality.
    /// </summary>
    public class ContextEnricherHook : GenerationHookBase
    {
        public override string HookId => "ContextEnricherHook";
        public override string HookName => "Context Enricher Hook";

        public bool IncludeComponentInfo { get; set; } = true;
        public bool IncludeSceneHierarchy { get; set; } = true;
        public bool IncludeGameObjectTags { get; set; } = true;

        /// <summary>
        /// Pre-context: Inject custom context data before LLM prompt building
        /// This hook modifies the context dict that will be serialized into the prompt
        /// </summary>
        public override async Task<HookResult<Dictionary<string, object>>> OnPreContext(PreContextContext context)
        {
            if (context.EnrichmentContext == null)
            {
                context.EnrichmentContext = new Dictionary<string, object>();
            }

            // Inject enhanced metadata about selected objects
            if (IncludeComponentInfo)
            {
                InjectComponentMetadata(context.TargetObjects, context.EnrichmentContext);
            }

            if (IncludeSceneHierarchy)
            {
                InjectSceneHierarchy(context.TargetObjects, context.EnrichmentContext);
            }

            if (IncludeGameObjectTags)
            {
                InjectGameObjectTags(context.TargetObjects, context.EnrichmentContext);
            }

            Debug.Log($"[ContextEnricherHook] Enriched context with {context.EnrichmentContext.Count} entries");
            return HookResult<Dictionary<string, object>>.OkResult(context.EnrichmentContext);
        }

        /// <summary>
        /// Inject detailed component information for each target
        /// </summary>
        private void InjectComponentMetadata(List<GameObject> targets, Dictionary<string, object> context)
        {
            var componentInfo = new List<Dictionary<string, object>>();

            foreach (var target in targets)
            {
                var components = target.GetComponents<Component>();
                var componentList = components
                    .Where(c => c != null)
                    .Select(c => new Dictionary<string, object>
                    {
                        { "type", c.GetType().Name },
                        { "enabled", c.enabled },
                        { "hasScriptReference", c is MonoBehaviour }
                    })
                    .ToList();

                componentInfo.Add(new Dictionary<string, object>
                {
                    { "gameObjectName", target.name },
                    { "componentCount", componentList.Count },
                    { "components", componentList }
                });
            }

            context["componentMetadata"] = componentInfo;
        }

        /// <summary>
        /// Inject scene hierarchy context (parent-child relationships)
        /// </summary>
        private void InjectSceneHierarchy(List<GameObject> targets, Dictionary<string, object> context)
        {
            var hierarchyInfo = new List<Dictionary<string, object>>();

            foreach (var target in targets)
            {
                var hierarchy = new Dictionary<string, object>
                {
                    { "name", target.name },
                    { "depth", GetHierarchyDepth(target) },
                    { "parentName", target.transform.parent != null ? target.transform.parent.gameObject.name : "Root" },
                    { "childCount", target.transform.childCount },
                    { "isRootObject", target.transform.parent == null }
                };

                hierarchyInfo.Add(hierarchy);
            }

            context["hierarchyInfo"] = hierarchyInfo;
        }

        /// <summary>
        /// Inject tag and layer information
        /// </summary>
        private void InjectGameObjectTags(List<GameObject> targets, Dictionary<string, object> context)
        {
            var tagsAndLayers = new List<Dictionary<string, object>>();

            foreach (var target in targets)
            {
                tagsAndLayers.Add(new Dictionary<string, object>
                {
                    { "gameObjectName", target.name },
                    { "tag", target.tag },
                    { "layer", LayerMask.LayerToName(target.layer) },
                    { "activeInHierarchy", target.activeInHierarchy },
                    { "activeSelf", target.activeSelf }
                });
            }

            context["tagsAndLayers"] = tagsAndLayers;
        }

        /// <summary>
        /// Calculate depth in scene hierarchy
        /// </summary>
        private int GetHierarchyDepth(GameObject gameObject)
        {
            int depth = 0;
            var current = gameObject.transform.parent;

            while (current != null)
            {
                depth++;
                current = current.parent;
            }

            return depth;
        }

        /// <summary>
        /// Optionally react to completion with context that was actually used
        /// </summary>
        public override async Task<HookResult<HookUnit>> OnPostComplete(PostCompleteContext context)
        {
            if (context.Status == PostCompleteContext.CompletionStatus.Success)
            {
                Debug.Log($"[ContextEnricherHook] Successfully generated {context.ClassName} with enriched context");
            }

            return await base.OnPostComplete(context);
        }
    }
}
