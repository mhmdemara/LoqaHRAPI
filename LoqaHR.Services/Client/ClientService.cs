using LoqaHR.Core.Restriction;
using LoqaHR.Access.DbContext;
using LoqaHR.Access.Dtos;
using LoqaHR.Access.Models.Customers;
using LoqaHR.Dtos.Client;
using Microsoft.EntityFrameworkCore;

namespace LoqaHR.Services.Client
{
    public class ClientService : IClient
    {
        private readonly AppDbContext _context;
        private readonly IRestriction _restriction;

        public ClientService(AppDbContext context, IRestriction restriction)
        {
            _context = context;
            _restriction = restriction;
        }

        public async Task<ResponseDTO> Create(CreateUpdateRequest Request, int userId)
        {
            var user = await _context.Users.FirstOrDefaultAsync(x => x.Id == userId);
            var _canCreateClient = await _restriction.CanCreateClient(user.TenantId.Value);
            if (!_canCreateClient)
            {
                return ResponseDTO.Error("Limit exceeded, kindly contact admin");
            }

            ClientModel client = new ClientModel
            {
                Name = Request.Name,
                Address = Request.Address,
                PhoneNumber = Request.PhoneNumber,
                Longitude = Request.Longitude,
                Latitude = Request.Latitude,
                City = Request.City,
                ContactPerson = Request.ContactPerson,
                Radius = Request.Radius,
                Remarks = Request.Remarks,
                Email = Request.Email,
                //SignBoardRequests = Request.SignBoardRequests,
                CreatedAt = DateTime.Now,
                UpdatedAt = DateTime.Now,
                //Status = LoqaHR.Access.Enum.ClientStatus.,
            };

            _context.Add(client);
            await _context.SaveChangesAsync();

            return ResponseDTO.Succeeded(_data: client);
        }

        public async Task<ResponseDTO> Delete(int clientId)
        {
            var client = await _context.Clients.FirstOrDefaultAsync(x => x.Id == clientId);

            if (client == null) return new ResponseDTO { Message = "Invalid client id" };

            _context.Remove(client);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded(_data: client);
        }

        public async Task<ResponseDTO> GetAll()
        {
            var clients = await _context.Clients
                  .OrderBy(x => x.Name)
                  .Select(x => new ClientDto
                  {
                      Id = x.Id,
                      Name = x.Name,
                      Address = x.Address,
                      City = x.City,
                      ContactPerson = x.ContactPerson,
                      Email = x.Email,
                      Latitude = x.Latitude,
                      Longitude = x.Longitude,
                      PhoneNumber = x.PhoneNumber,
                      CreatedAt = x.CreatedAt.ToString("dd/MM/yyyy hh:mm tt"),
                      Status = x.Status.ToString()
                  }).Take(10)
                  .AsNoTracking()
                  .ToListAsync();

            return ResponseDTO.Succeeded(_data: clients);
        }

        public async Task<ResponseDTO> Update(CreateUpdateRequest request, int clientId, int userId)
        {
            var client = await _context.Clients.FirstOrDefaultAsync(x => x.Id == clientId);

            if (client == null) return new ResponseDTO { Message = "Invalid client id" };

            client.Name = string.IsNullOrEmpty(request.Name) || client.Name == request.Name ? client.Name : request.Name;
            client.PhoneNumber = string.IsNullOrEmpty(request.PhoneNumber) || client.PhoneNumber == request.PhoneNumber ? client.PhoneNumber : request.PhoneNumber;
            client.Address = string.IsNullOrEmpty(request.Address) || client.Address == request.Address ? client.Address : request.Address;
            client.City = string.IsNullOrEmpty(request.City) || client.City == request.City ? client.City : request.City;
            client.Radius = request.Radius == 0 || client.Radius == request.Radius ? client.Radius : request.Radius;
            //client.Status = clientModel.Status == null || client.Status == clientModel.Status ? client.Status : clientModel.Status;
            client.ContactPerson = string.IsNullOrEmpty(request.ContactPerson) || client.ContactPerson == request.ContactPerson ? client.ContactPerson : request.ContactPerson;
            client.Email = string.IsNullOrEmpty(request.Email) || client.Email == request.Email ? client.Email : request.Email;
            client.Latitude = request.Latitude == 0 || client.Latitude == request.Latitude ? client.Latitude : request.Latitude;
            client.Longitude = request.Longitude == 0 || client.Longitude == request.Longitude ? client.Longitude : request.Longitude;
            client.UpdatedAt = DateTime.Now;

            _context.Update(client);
            await _context.SaveChangesAsync();
            return ResponseDTO.Succeeded(_data: client);
        }
    }
}
