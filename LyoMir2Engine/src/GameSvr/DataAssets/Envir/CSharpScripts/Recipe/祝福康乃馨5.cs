using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/祝福康乃馨5.txt
    /// Key：Recipe/祝福康乃馨5
    /// </summary>
    public sealed class Recipe______5_b87e5a33 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/祝福康乃馨5")
            {
                Amount = 1,
                Chance = 24,
                Gold = 3000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福康乃馨4"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福油"));

            registry.Recipes.Register(recipe);
        }
    }
}
