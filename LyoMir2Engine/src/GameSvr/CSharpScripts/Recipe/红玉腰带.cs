using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/红玉腰带.txt
    /// Key：Recipe/红玉腰带
    /// </summary>
    public sealed class Recipe______ee0afd35 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/红玉腰带")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("红宝石矿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("青铜腰带"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("红线", count: 15));

            registry.Recipes.Register(recipe);
        }
    }
}
