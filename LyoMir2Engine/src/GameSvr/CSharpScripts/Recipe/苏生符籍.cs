using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/苏生符籍.txt
    /// Key：Recipe/苏生符籍
    /// </summary>
    public sealed class Recipe______c0305806 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/苏生符籍")
            {
                Amount = 1,
                Chance = 100,
                Gold = 1000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("太阳水"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("护身符"));

            registry.Recipes.Register(recipe);
        }
    }
}
