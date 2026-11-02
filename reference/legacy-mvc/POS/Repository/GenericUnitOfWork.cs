using POS.Models;
using POS.Repository;
using System;

namespace POS.Repository
{
    public class GenericUnitOfWork
    {
        private POSDBMEntities db = new POSDBMEntities();
        public IRepository<T> GetRepositoryInstance<T>() where T : class
        {
            return new GenericRepository<T>(db);
        }
        public void SaveChanges()
        {
            db.SaveChanges();
        }

        protected virtual void Dispose(bool disposing)
        {
            if (!this.disposed)
            {
                if (disposing)
                {
                    db.Dispose();
                }
            }
            this.disposed = true;
        }

        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        private bool disposed = false;
    }
}