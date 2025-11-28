using Gridify;

namespace FirebirdAdmin.DTOs
{
    public class ApiQuery : GridifyQuery, IGridifyQuery
    {
        const int DefaultPageSize = 10;
        const int DefaultPageNumber = 1;

        public ApiQuery()
        {
        }

        public ApiQuery(int? page, int? pageSize, string? filter, string? orderBy = null)
            : base(page ?? DefaultPageNumber, pageSize ?? DefaultPageSize, filter, orderBy)
        {
        }
    }
}