using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
namespace POS.Repository
{
    public interface IRepository<T> where T : class
    {
        IQueryable<T> SelectAll();//k
        IQueryable<T> GetAllRecordsIQueryable();//k
        int GetAllrecordCount();// k
        T GetFirstorDefaultByParameter(Expression<Func<T, bool>> wherePredict);     // k
        IEnumerable<T> GetListParameter(Expression<Func<T, bool>> wherePredict);    // k
        IEnumerable<T> Find(Expression<Func<T, bool>> expression); // k
        IEnumerable<T> GetRecordsToShow(int PageNo, int PageSize, int CurrentPage, Expression<Func<T, bool>> wherePredict, Expression<Func<T, int>> orderByPredict);
        T GetFirstorDefault(int id);  // k
        void Insert(T obj);  // k
        void Edit(T obj);
        void UpdateByWhereClause(Expression<Func<T, bool>> wherePredict, Action<T> ForEachPredict);  //k   
        void Delete(int id); // k
        void Truncate(Expression<Func<T, bool>> wherePredict); // k
        void DeleteByWhereClause(Expression<Func<T, bool>> wherePredict, Action<T> ForEachPredict);
        void AddRange(IEnumerable<T> obj);   // k
        void RemoveRange(IEnumerable<T> obj);  // k
        void Save();  
    }
}
