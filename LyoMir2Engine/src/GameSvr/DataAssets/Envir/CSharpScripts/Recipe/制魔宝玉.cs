using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/制魔宝玉.txt
    /// Key：Recipe/制魔宝玉
    /// </summary>
    public sealed class Recipe______60b535b8 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/制魔宝玉")
            {
                Amount = 1,
                Chance = 100,
                Gold = 5000,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("木青石(小)"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("金戒指"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("修复油"));

            registry.Recipes.Register(recipe);
        }
    }
}
