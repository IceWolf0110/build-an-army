import { Router } from 'express'; 
import { buyDAA, buySkin, buyUpgrade, confirmClaimDAA, getUserDataAPI, requesClaimDAA, requestSwap, selectSkin } from '../services/userDataServices';


const usersDataRouter = Router();

//usersDataRouter.get('/getClaimPayload', getClaimPayload);
usersDataRouter.get('/userData', getUserDataAPI);
usersDataRouter.post('/buyUpgrade', buyUpgrade);
usersDataRouter.post('/buySkin', buySkin);
usersDataRouter.post('/selectSkin', selectSkin);
usersDataRouter.post('/buyDAA', buyDAA);
usersDataRouter.post('/get-claim-payload', requesClaimDAA);
usersDataRouter.post('/confirm-claim-payload', confirmClaimDAA);
usersDataRouter.post('/request-swap', requestSwap);

export default usersDataRouter; 