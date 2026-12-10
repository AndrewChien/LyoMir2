using System;
using GameSvr.Scripting;

namespace LomScripts.Recipe.Generated
{
    /// <summary>
    /// 自动生成：对齐 Envir/Recipe/攻击汤.txt
    /// Key：Recipe/攻击汤
    /// </summary>
    public sealed class Recipe_____f6700101 : IScriptModule
    {
        public void Register(ScriptRegistry registry)
        {
            var recipe = new RecipeDefinition("Recipe/攻击汤")
            {
                Amount = 1,
                Chance = 100,
                Gold = 100,
            };

            recipe.Ingredients.Add(new RecipeIngredientDefinition("鸡肉"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("人参"));
            recipe.Ingredients.Add(new RecipeIngredientDefinition("破坏药水"));

            registry.Recipes.Register(recipe);
        }
    }
}
