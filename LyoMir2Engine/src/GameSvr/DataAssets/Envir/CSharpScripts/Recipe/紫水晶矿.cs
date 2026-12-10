using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/紫水晶矿.txt
    /// Key：Recipe/紫水晶矿
    /// </summary>
    public sealed class Recipe______4ed75023 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/紫水晶矿")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("红宝石矿", count: 4));

            registry.Recipes.Register(recipe);
        }
    }
}
