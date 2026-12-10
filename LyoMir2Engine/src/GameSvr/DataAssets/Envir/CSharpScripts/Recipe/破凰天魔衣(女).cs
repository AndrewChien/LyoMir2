using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/破凰天魔衣(女).txt
    /// Key：Recipe/破凰天魔衣(女)
    /// </summary>
    public sealed class Recipe__________ada579e9 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/破凰天魔衣(女)")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("沃玛号角"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("祖玛头像"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("邪眼骷髅"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("祝福油"));

            registry.Recipes.Register(recipe);
        }
    }
}
