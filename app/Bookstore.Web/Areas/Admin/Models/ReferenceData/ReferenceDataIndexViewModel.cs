using Bookstore.Domain.ReferenceData;
using Bookstore.Domain;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.Collections.Generic;
using System.Linq;

namespace Bookstore.Web.Areas.Admin.Models.ReferenceData
{
    public class ReferenceDataIndexViewModel : PaginatedViewModel
    {
        public List<ReferenceDataIndexItemViewModel> Items { get; set; } = new();

        public ReferenceDataFilters Filters { get; set; }

        public ReferenceDataIndexViewModel(IPaginatedList<ReferenceDataItem> items, ReferenceDataFilters filters)
        {
            Filters = filters;

            foreach (var item in items)
            {
                Items.Add(new ReferenceDataIndexItemViewModel
                {
                    Id = item.Id,
                    DataType = item.DataType,
                    Text = item.Text
                });
            }

            PageIndex = items.PageIndex;
            PageSize = items.Count;
            PageCount = items.TotalPages;
            HasNextPage = items.HasNextPage;
            HasPreviousPage = items.HasPreviousPage;
            PaginationButtons = items.GetPageList(5).ToList();
        }
    }

    public class ReferenceDataIndexItemViewModel
    {
        public int Id { get; set; }
        public ReferenceDataType DataType { get; set; }
        public string? Text { get; set; }
    }
}
