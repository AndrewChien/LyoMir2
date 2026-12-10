using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/食人花果茶.txt
    /// Key：Recipe/食人花果茶
    /// </summary>
    public sealed class Recipe_______bedf77a3 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/食人花果茶")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("虫腿"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("食人花果实", count: 3));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("太阳水"));

            registry.Recipes.Register(recipe);
        }
    }
}
