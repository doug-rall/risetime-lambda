using System;
using System.Collections.Generic;
using System.Linq.Expressions;

namespace sserr.Common
{
	public static class RulesEngine
	{
		public static bool Apply<T>(DataContext context, Guid ruleSetId, T obj)
		{
			//make this cached
			var set = context.GetRuleSet(ruleSetId);

			foreach (var rule in set.rules)
			{
				//make this cached
				if (!CompileRule<T>(rule)(obj))
				{
					return false;
				}
			}

			return true;
		}

		public static IEnumerable<T> ApplyToSet<T>(DataContext context, Guid ruleSetId, IEnumerable<T> set)
		{
			var list = new List<T>();

			foreach (var obj in set)
			{
				if (Apply<T>(context, ruleSetId, obj))
				{
					list.Add(obj);
				}
			}

			return list;
		}

		private static Expression BuildExpr<T>(Rule r, ParameterExpression param)
		{
			var left = MemberExpression.Property(param, r.memberName);
			var tProp = typeof(T).GetProperty(r.memberName).PropertyType;
			ExpressionType tBinary;

			if (ExpressionType.TryParse(r.operation, out tBinary))
			{
				var right = Expression.Constant(Convert.ChangeType(r.targetValue, tProp));
				return Expression.MakeBinary(tBinary, left, right);
			}
			else
			{
				var method = tProp.GetMethod(r.operation);
				var tParam = method.GetParameters()[0].ParameterType;
				var right = Expression.Constant(Convert.ChangeType(r.targetValue, tParam));

				return Expression.Call(left, method, right);
			}
		}

		private static Func<T, bool> CompileRule<T>(Rule r)
		{
			var paramUser = Expression.Parameter(typeof(T));
			Expression expr = BuildExpr<T>(r, paramUser);

			return Expression.Lambda<Func<T, bool>>(expr, paramUser).Compile();
		}
	}
}
