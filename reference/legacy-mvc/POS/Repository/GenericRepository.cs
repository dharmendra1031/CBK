using POS.Models;
using POS.Repository;
using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Linq.Expressions;

public class GenericRepository<T> : IRepository<T> where T : class
{
    private POSDBMEntities db;
    DbSet<T> dbset;

    public GenericRepository(POSDBMEntities _db)
    {
        db = _db;
        dbset = db.Set<T>();
    }

    public IQueryable<T> SelectAll()
    {
        return dbset;
    }

    public IQueryable<T> GetAllRecordsIQueryable()
    {
        return dbset;
    }

    public int GetAllrecordCount()
    {
        return dbset.Count();
    }

    public T GetFirstorDefaultByParameter(Expression<Func<T, bool>> wherePredict)
    {
        return dbset.FirstOrDefault(wherePredict);
    }

    public IEnumerable<T> GetListParameter(Expression<Func<T, bool>> wherePredict)
    {
        return dbset.Where(wherePredict).ToList();
    }

    public IEnumerable<T> Find(Expression<Func<T, bool>> expression)
    {
        return dbset.Where(expression); // IQueryable bhi return ho sakta hai
    }

    public T GetFirstorDefault(int id)
    {
        return dbset.Find(id);
    }

    public void Insert(T obj)
    {
        dbset.Add(obj);   // ❗ Save yaha nahi
        Save();
    }

    public void Edit(T obj)
    {

        db.Entry(obj).State = EntityState.Modified;
        Save();
    }

    public void Delete(int id)
    {
        var entity = dbset.Find(id);
        if (entity != null)
            dbset.Remove(entity);
    
        Save();
    }

    public void Save()
    {
        db.SaveChanges();
    }

    public IEnumerable<T> GetRecordsToShow(
        int PageNo,
        int PageSize,
        int CurrentPage,
        Expression<Func<T, bool>> wherePredict,
        Expression<Func<T, int>> orderByPredict)
    {
        var query = dbset.AsQueryable();

        if (wherePredict != null)
            query = query.Where(wherePredict);

        return query
            .OrderBy(orderByPredict)
            .Skip((CurrentPage - 1) * PageSize)
            .Take(PageSize)
            .ToList();
    }

    public void UpdateByWhereClause(Expression<Func<T, bool>> wherePredict, Action<T> ForEachPredict)
    {
        var data = dbset.Where(wherePredict).ToList();
        data.ForEach(ForEachPredict);
        Save();
    }

    public void DeleteByWhereClause(Expression<Func<T, bool>> wherePredict, Action<T> ForEachPredict)
    {
        var data = dbset.Where(wherePredict).ToList();
        dbset.RemoveRange(data);   // ❗ actual delete
        Save();
    }

    public void Truncate()
    {
        var data = dbset.ToList();
        dbset.RemoveRange(data);
        Save();
    }

    public void Truncate(Expression<Func<T, bool>> wherePredict)
    {
        var data = dbset.Where(wherePredict).ToList();
        dbset.RemoveRange(data);
        Save();
    }

    public void AddRange(IEnumerable<T> obj)
    {
        dbset.AddRange(obj);
        Save();
    }

    public void RemoveRange(IEnumerable<T> obj)
    {
        dbset.RemoveRange(obj);
        Save();
    }
   
}