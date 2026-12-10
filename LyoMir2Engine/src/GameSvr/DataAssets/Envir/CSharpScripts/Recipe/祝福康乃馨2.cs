using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/祝福康乃馨2.txt
    /// Key：Recipe/祝福康乃馨2
    /// </summary>
    public sealed class Recipe______2_10adade0 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/祝福康乃馨2")
            {
                Amount = 1,
                Chance = 48,
                Gold = 1500,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福康乃馨1"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福油"));

            registry.Recipes.Register(recipe);
        }
    }
}
