using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/强化软玉腰带.txt
    /// Key：Recipe/强化软玉腰带
    /// </summary>
    public sealed class Recipe________04c25ce6 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/强化软玉腰带")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("软玉", count: 2));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("软玉腰带"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("大骨头", count: 80));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("黑线", count: 120));

            registry.Recipes.Register(recipe);
        }
    }
}
