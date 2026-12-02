using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Biblioteca.Data;
using Biblioteca.Models;

namespace Biblioteca.Controllers
{
    public class OrdersController : Controller
    {
        private readonly LibraryContext _context;

        public OrdersController(LibraryContext context)
        {
            _context = context;
        }

        // GET: Orders
        public async Task<IActionResult> Index(int? customerId)
        {
            ViewData["CustomerID"] = new SelectList(
                _context.Customer.OrderBy(c => c.Name),
                "CustomerID", "Name", customerId);

            var orders = _context.Order
                .Include(o => o.Customer)
                .Include(o => o.Book)
                .AsNoTracking()
                .AsQueryable();

            if (customerId.HasValue)
            {
                orders = orders.Where(
                    o => o.CustomerID == customerId.Value);
            }

            return View(await orders
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync());
        }

        // GET: Orders/Details/5
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
                return NotFound();

            var order = await _context.Order
                .Include(o => o.Customer)
                .Include(o => o.Book)
                .AsNoTracking()
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null)
                return NotFound();

            return View(order);
        }

        // GET: Orders/Create
        public IActionResult Create()
        {
            PopulateDropDowns();

            return View(new Order
            {
                OrderDate = DateTime.Today
            });
        }

        // POST: Orders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("CustomerID,BookID,OrderDate")] Order order)
        {
            ModelState.Remove("Customer");
            ModelState.Remove("Book");

            if (ModelState.IsValid)
            {
                _context.Add(order);
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            PopulateDropDowns(order);
            return View(order);
        }

        // GET: Orders/Edit/5
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null)
                return NotFound();

            var order = await _context.Order.FindAsync(id);

            if (order == null)
                return NotFound();

            PopulateDropDowns(order);

            return View(order);
        }

        // POST: Orders/Edit/5
        [HttpPost, ActionName("Edit")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditPost(int? id)
        {
            if (id == null)
                return NotFound();

            var orderToUpdate = await _context.Order
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (orderToUpdate == null)
                return NotFound();

            if (await TryUpdateModelAsync(orderToUpdate, "",
                o => o.CustomerID,
                o => o.BookID,
                o => o.OrderDate))
            {
                await _context.SaveChangesAsync();

                return RedirectToAction(nameof(Index));
            }

            PopulateDropDowns(orderToUpdate);

            return View(orderToUpdate);
        }

        // GET: Orders/Delete/5
        public async Task<IActionResult> Delete(int? id)
        {
            if (id == null)
                return NotFound();

            var order = await _context.Order
                .Include(o => o.Customer)
                .Include(o => o.Book)
                .FirstOrDefaultAsync(o => o.OrderID == id);

            if (order == null)
                return NotFound();

            return View(order);
        }

        // POST: Orders/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var order = await _context.Order.FindAsync(id);

            if (order != null)
            {
                _context.Order.Remove(order);
                await _context.SaveChangesAsync();
            }

            return RedirectToAction(nameof(Index));
        }

        private void PopulateDropDowns(Order? order = null)
        {
            ViewData["CustomerID"] = new SelectList(
                _context.Customer.OrderBy(c => c.Name),
                "CustomerID", "Name", order?.CustomerID);

            ViewData["BookID"] = new SelectList(
                _context.Book.OrderBy(b => b.Title),
                "ID", "Title", order?.BookID);
        }
    }
}